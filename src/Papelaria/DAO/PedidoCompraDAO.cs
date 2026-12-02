using System.Data;
using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.DAO
{
    public class PedidoCompraDAO
    {
        /// <summary>Grava o pedido e seus itens (N:N Pedido-Produto) em uma transação.</summary>
        public int Inserir(PedidoCompra pedido)
        {
            if (pedido.Itens.Count == 0)
                throw new RegraNegocioException("Adicione pelo menos um item ao pedido.");

            pedido.ValorTotal = pedido.Itens.Sum(i => i.Subtotal);
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                const string sql = @"INSERT INTO pedidos_compra (id_fornecedor, id_usuario, status, valor_total, observacao)
                                     VALUES (@forn, @usu, 'ABERTO', @total, @obs);
                                     SELECT LAST_INSERT_ID();";
                using (var cmd = new MySqlCommand(sql, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@forn", pedido.IdFornecedor);
                    cmd.Parameters.AddWithValue("@usu", pedido.IdUsuario);
                    cmd.Parameters.AddWithValue("@total", pedido.ValorTotal);
                    cmd.Parameters.AddWithValue("@obs", DbHelper.Valor(pedido.Observacao));
                    pedido.IdPedido = Convert.ToInt32(cmd.ExecuteScalar());
                }

                const string sqlItem = @"INSERT INTO itens_pedido_compra (id_pedido, id_produto, quantidade, custo_unitario, subtotal)
                                         VALUES (@ped, @prod, @qtd, @custo, @sub)";
                foreach (var item in pedido.Itens)
                {
                    using var cmd = new MySqlCommand(sqlItem, conexao, transacao);
                    cmd.Parameters.AddWithValue("@ped", pedido.IdPedido);
                    cmd.Parameters.AddWithValue("@prod", item.IdProduto);
                    cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                    cmd.Parameters.AddWithValue("@custo", item.CustoUnitario);
                    cmd.Parameters.AddWithValue("@sub", item.Subtotal);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar("INSERIR", "pedidos_compra", pedido.IdPedido, $"Total {pedido.ValorTotal:C2}", conexao, transacao);
                transacao.Commit();
                return pedido.IdPedido;
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Recebe o pedido: dá entrada de todos os itens no estoque, atualiza o custo
        /// dos produtos e marca o pedido como RECEBIDO — tudo na mesma transação.
        /// </summary>
        public void Receber(int idPedido, int idUsuario)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                VerificarAberto(conexao, transacao, idPedido);

                var itens = new List<(int prod, int qtd, decimal custo)>();
                using (var cmd = new MySqlCommand("SELECT id_produto, quantidade, custo_unitario FROM itens_pedido_compra WHERE id_pedido = @id",
                                                  conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idPedido);
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) itens.Add((r.GetInt32(0), r.GetInt32(1), r.GetDecimal(2)));
                }

                foreach (var (prod, qtd, custo) in itens)
                {
                    EstoqueDAO.Movimentar(conexao, transacao, prod, TipoMovimentacao.ENTRADA, qtd,
                                          $"Recebimento do pedido de compra #{idPedido}", idUsuario, idPedido: idPedido);
                    using var cmd = new MySqlCommand("UPDATE produtos SET preco_custo = @custo WHERE id_produto = @id", conexao, transacao);
                    cmd.Parameters.AddWithValue("@custo", custo);
                    cmd.Parameters.AddWithValue("@id", prod);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new MySqlCommand("UPDATE pedidos_compra SET status = 'RECEBIDO', data_recebimento = NOW() WHERE id_pedido = @id",
                                                  conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idPedido);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar("RECEBER", "pedidos_compra", idPedido, $"{itens.Count} item(ns) recebidos", conexao, transacao);
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        public void Cancelar(int idPedido)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                VerificarAberto(conexao, transacao, idPedido);
                using (var cmd = new MySqlCommand("UPDATE pedidos_compra SET status = 'CANCELADO' WHERE id_pedido = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idPedido);
                    cmd.ExecuteNonQuery();
                }
                AuditoriaDAO.Registrar("CANCELAR", "pedidos_compra", idPedido, null, conexao, transacao);
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        private static void VerificarAberto(MySqlConnection conexao, MySqlTransaction transacao, int idPedido)
        {
            using var cmd = new MySqlCommand("SELECT status FROM pedidos_compra WHERE id_pedido = @id FOR UPDATE", conexao, transacao);
            cmd.Parameters.AddWithValue("@id", idPedido);
            var status = cmd.ExecuteScalar()?.ToString();
            if (status == null) throw new RegraNegocioException("Pedido não encontrado.");
            if (status != "ABERTO") throw new RegraNegocioException($"O pedido está {status} e não pode mais ser alterado.");
        }

        public List<PedidoCompra> Listar(string status = null)
        {
            const string sql = @"
                SELECT pc.*, COALESCE(f.nome_fantasia, f.razao_social) AS fornecedor, u.login AS usuario
                FROM pedidos_compra pc
                JOIN fornecedores f ON f.id_fornecedor = pc.id_fornecedor
                JOIN usuarios u ON u.id_usuario = pc.id_usuario
                WHERE (@status IS NULL OR pc.status = @status)
                ORDER BY pc.data_pedido DESC";
            var lista = new List<PedidoCompra>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@status", DbHelper.Valor(status));
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new PedidoCompra
                {
                    IdPedido = DbHelper.Int(r, "id_pedido"),
                    IdFornecedor = DbHelper.Int(r, "id_fornecedor"),
                    Fornecedor = DbHelper.Str(r, "fornecedor"),
                    IdUsuario = DbHelper.Int(r, "id_usuario"),
                    Usuario = DbHelper.Str(r, "usuario"),
                    DataPedido = DbHelper.Data(r, "data_pedido"),
                    DataRecebimento = DbHelper.DataNull(r, "data_recebimento"),
                    Status = DbHelper.Str(r, "status"),
                    ValorTotal = DbHelper.Dec(r, "valor_total"),
                    Observacao = DbHelper.Str(r, "observacao")
                });
            return lista;
        }

        public DataTable ListarItens(int idPedido) =>
            DbHelper.Consultar(@"
                SELECT p.nome AS Produto, i.quantidade AS Qtd, i.custo_unitario AS CustoUnitario, i.subtotal AS Subtotal
                FROM itens_pedido_compra i JOIN produtos p ON p.id_produto = i.id_produto
                WHERE i.id_pedido = @id ORDER BY p.nome",
                new MySqlParameter("@id", idPedido));
    }
}
