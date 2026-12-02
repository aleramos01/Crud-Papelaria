using System.Data;
using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.DAO
{
    /// <summary>Controle de estoque: saldo e movimentações de entrada/saída.</summary>
    public class EstoqueDAO
    {
        /// <summary>
        /// Movimentação manual (ajuste, avaria, reposição avulsa) executada em transação própria.
        /// </summary>
        public void RegistrarMovimentacao(int idProduto, TipoMovimentacao tipo, int quantidade, string motivo, int idUsuario)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                Movimentar(conexao, transacao, idProduto, tipo, quantidade, motivo, idUsuario);
                AuditoriaDAO.Registrar(tipo.ToString(), "estoque", idProduto, $"{quantidade} un. - {motivo}", conexao, transacao);
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Núcleo da movimentação de estoque, reutilizado por Venda, Pedido de Compra e Produto.
        /// Deve ser chamado DENTRO de uma transação: bloqueia a linha do estoque (FOR UPDATE),
        /// valida o saldo, atualiza a quantidade e grava o histórico.
        /// </summary>
        public static void Movimentar(MySqlConnection conexao, MySqlTransaction transacao,
                                      int idProduto, TipoMovimentacao tipo, int quantidade, string motivo,
                                      int idUsuario, int? idVenda = null, int? idPedido = null)
        {
            if (quantidade <= 0)
                throw new RegraNegocioException("A quantidade da movimentação deve ser maior que zero.");

            // 1. Lê o saldo atual bloqueando a linha para evitar concorrência
            int saldo;
            string nomeProduto;
            using (var cmd = new MySqlCommand(@"SELECT e.quantidade, p.nome
                                                FROM estoque e JOIN produtos p ON p.id_produto = e.id_produto
                                                WHERE e.id_produto = @id FOR UPDATE", conexao, transacao))
            {
                cmd.Parameters.AddWithValue("@id", idProduto);
                using var r = cmd.ExecuteReader();
                if (!r.Read())
                    throw new RegraNegocioException($"Produto {idProduto} não possui registro de estoque.");
                saldo = r.GetInt32("quantidade");
                nomeProduto = r.GetString("nome");
            }

            if (tipo == TipoMovimentacao.SAIDA && saldo < quantidade)
                throw new RegraNegocioException(
                    $"Estoque insuficiente para \"{nomeProduto}\". Disponível: {saldo}, solicitado: {quantidade}.");

            // 2. Atualiza o saldo
            string sinal = tipo == TipoMovimentacao.ENTRADA ? "+" : "-";
            using (var cmd = new MySqlCommand($"UPDATE estoque SET quantidade = quantidade {sinal} @qtd WHERE id_produto = @id",
                                              conexao, transacao))
            {
                cmd.Parameters.AddWithValue("@qtd", quantidade);
                cmd.Parameters.AddWithValue("@id", idProduto);
                cmd.ExecuteNonQuery();
            }

            // 3. Registra o histórico
            const string sqlMov = @"INSERT INTO movimentacoes_estoque
                                    (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, id_pedido)
                                    VALUES (@prod, @usu, @tipo, @qtd, @motivo, @venda, @pedido)";
            using (var cmd = new MySqlCommand(sqlMov, conexao, transacao))
            {
                cmd.Parameters.AddWithValue("@prod", idProduto);
                cmd.Parameters.AddWithValue("@usu", idUsuario);
                cmd.Parameters.AddWithValue("@tipo", tipo.ToString());
                cmd.Parameters.AddWithValue("@qtd", quantidade);
                cmd.Parameters.AddWithValue("@motivo", motivo);
                cmd.Parameters.AddWithValue("@venda", DbHelper.Valor(idVenda));
                cmd.Parameters.AddWithValue("@pedido", DbHelper.Valor(idPedido));
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Histórico de movimentações com filtros por período, produto e tipo.</summary>
        public List<MovimentacaoEstoque> ListarMovimentacoes(DateTime inicio, DateTime fim, int? idProduto = null, string tipo = null)
        {
            const string sql = @"
                SELECT m.*, p.nome AS produto, u.login AS usuario
                FROM movimentacoes_estoque m
                JOIN produtos p ON p.id_produto = m.id_produto
                JOIN usuarios u ON u.id_usuario = m.id_usuario
                WHERE m.data_movimentacao >= @inicio AND m.data_movimentacao < @fim
                  AND (@prod IS NULL OR m.id_produto = @prod)
                  AND (@tipo IS NULL OR m.tipo = @tipo)
                ORDER BY m.data_movimentacao DESC, m.id_movimentacao DESC";
            var lista = new List<MovimentacaoEstoque>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@inicio", inicio.Date);
            cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1));
            cmd.Parameters.AddWithValue("@prod", DbHelper.Valor(idProduto));
            cmd.Parameters.AddWithValue("@tipo", DbHelper.Valor(tipo));
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new MovimentacaoEstoque
                {
                    IdMovimentacao = DbHelper.Int(r, "id_movimentacao"),
                    IdProduto = DbHelper.Int(r, "id_produto"),
                    Produto = DbHelper.Str(r, "produto"),
                    IdUsuario = DbHelper.Int(r, "id_usuario"),
                    Usuario = DbHelper.Str(r, "usuario"),
                    Tipo = Enum.Parse<TipoMovimentacao>(DbHelper.Str(r, "tipo")),
                    Quantidade = DbHelper.Int(r, "quantidade"),
                    Motivo = DbHelper.Str(r, "motivo"),
                    IdVenda = DbHelper.IntNull(r, "id_venda"),
                    IdPedido = DbHelper.IntNull(r, "id_pedido"),
                    DataMovimentacao = DbHelper.Data(r, "data_movimentacao")
                });
            return lista;
        }

        /// <summary>Consulta a view de produtos com estoque baixo.</summary>
        public DataTable ListarEstoqueBaixo() =>
            DbHelper.Consultar(@"SELECT id_produto AS Codigo, nome AS Produto, categoria AS Categoria,
                                        quantidade AS Quantidade, estoque_minimo AS Minimo
                                 FROM vw_estoque_baixo ORDER BY (quantidade - estoque_minimo), nome");
    }
}
