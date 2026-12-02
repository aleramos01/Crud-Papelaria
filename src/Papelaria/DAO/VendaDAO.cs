using System.Data;
using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.DAO
{
    public class VendaDAO
    {
        /// <summary>
        /// Registra a venda em UMA transação:
        ///   1. confirma o preço (com promoção vigente) de cada item no banco;
        ///   2. insere o cabeçalho da venda;
        ///   3. insere os itens (N:N Venda-Produto);
        ///   4. dá baixa automática no estoque (com validação de saldo);
        ///   5. registra auditoria.
        /// Qualquer falha desfaz tudo (rollback).
        /// </summary>
        public int Registrar(Venda venda)
        {
            if (venda.Itens.Count == 0)
                throw new RegraNegocioException("Adicione pelo menos um produto à venda.");

            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                // 1. Preço oficial vem do banco — evita valores adulterados/desatualizados na tela
                foreach (var item in venda.Itens)
                {
                    string sqlPreco = $@"SELECT p.preco_venda, {ProdutoDAO.SqlDescontoVigente} AS desconto
                                         FROM produtos p WHERE p.id_produto = @id AND p.ativo = 1";
                    using var cmd = new MySqlCommand(sqlPreco, conexao, transacao);
                    cmd.Parameters.AddWithValue("@id", item.IdProduto);
                    using var r = cmd.ExecuteReader();
                    if (!r.Read())
                        throw new RegraNegocioException($"Produto \"{item.Produto}\" não está disponível para venda.");
                    item.PrecoTabela = r.GetDecimal("preco_venda");
                    item.PrecoUnitario = Math.Round(item.PrecoTabela * (1 - r.GetDecimal("desconto") / 100m), 2);
                }
                venda.CalcularTotais();
                venda.DataVenda = DateTime.Now;

                // 2. Cabeçalho
                const string sqlVenda = @"INSERT INTO vendas (id_cliente, id_usuario, data_venda, forma_pagamento, subtotal, desconto, valor_total, status)
                                          VALUES (@cli, @usu, @data, @forma, @sub, @desc, @total, 'CONCLUIDA');
                                          SELECT LAST_INSERT_ID();";
                using (var cmd = new MySqlCommand(sqlVenda, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@cli", DbHelper.Valor(venda.IdCliente));
                    cmd.Parameters.AddWithValue("@usu", venda.IdUsuario);
                    cmd.Parameters.AddWithValue("@data", venda.DataVenda);
                    cmd.Parameters.AddWithValue("@forma", venda.FormaPagamento);
                    cmd.Parameters.AddWithValue("@sub", venda.Subtotal);
                    cmd.Parameters.AddWithValue("@desc", venda.Desconto);
                    cmd.Parameters.AddWithValue("@total", venda.ValorTotal);
                    venda.IdVenda = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 3 e 4. Itens + baixa no estoque
                const string sqlItem = @"INSERT INTO itens_venda (id_venda, id_produto, quantidade, preco_unitario, desconto_item, subtotal)
                                         VALUES (@venda, @prod, @qtd, @preco, @descItem, @sub)";
                foreach (var item in venda.Itens)
                {
                    using (var cmd = new MySqlCommand(sqlItem, conexao, transacao))
                    {
                        cmd.Parameters.AddWithValue("@venda", venda.IdVenda);
                        cmd.Parameters.AddWithValue("@prod", item.IdProduto);
                        cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                        cmd.Parameters.AddWithValue("@preco", item.PrecoUnitario);
                        cmd.Parameters.AddWithValue("@descItem", item.DescontoItem);
                        cmd.Parameters.AddWithValue("@sub", item.Subtotal);
                        cmd.ExecuteNonQuery();
                    }
                    EstoqueDAO.Movimentar(conexao, transacao, item.IdProduto, TipoMovimentacao.SAIDA,
                                          item.Quantidade, $"Venda #{venda.IdVenda}", venda.IdUsuario, idVenda: venda.IdVenda);
                }

                // 5. Auditoria
                AuditoriaDAO.Registrar("VENDA", "vendas", venda.IdVenda,
                    $"Total {venda.ValorTotal:C2} - {venda.Itens.Count} item(ns) - {venda.FormaPagamento}", conexao, transacao);

                transacao.Commit();
                return venda.IdVenda;
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Cancela a venda e devolve os itens ao estoque (transação).</summary>
        public void Cancelar(int idVenda, int idUsuario)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                using (var cmd = new MySqlCommand("SELECT status FROM vendas WHERE id_venda = @id FOR UPDATE", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idVenda);
                    var status = cmd.ExecuteScalar()?.ToString();
                    if (status == null) throw new RegraNegocioException("Venda não encontrada.");
                    if (status == "CANCELADA") throw new RegraNegocioException("Esta venda já está cancelada.");
                }

                var itens = new List<(int prod, int qtd)>();
                using (var cmd = new MySqlCommand("SELECT id_produto, quantidade FROM itens_venda WHERE id_venda = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idVenda);
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) itens.Add((r.GetInt32(0), r.GetInt32(1)));
                }

                foreach (var (prod, qtd) in itens)
                    EstoqueDAO.Movimentar(conexao, transacao, prod, TipoMovimentacao.ENTRADA, qtd,
                                          $"Cancelamento da venda #{idVenda}", idUsuario, idVenda: idVenda);

                using (var cmd = new MySqlCommand("UPDATE vendas SET status = 'CANCELADA' WHERE id_venda = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idVenda);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar("CANCELAR", "vendas", idVenda, "Venda cancelada e estoque devolvido", conexao, transacao);
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Histórico de vendas com filtros de período, cliente e status.</summary>
        public List<Venda> Listar(DateTime inicio, DateTime fim, string cliente = "", string status = null)
        {
            const string sql = @"
                SELECT v.*, COALESCE(c.nome, 'Consumidor final') AS cliente, u.nome AS vendedor
                FROM vendas v
                LEFT JOIN clientes c ON c.id_cliente = v.id_cliente
                JOIN usuarios u ON u.id_usuario = v.id_usuario
                WHERE v.data_venda >= @inicio AND v.data_venda < @fim
                  AND (@cliente = '' OR COALESCE(c.nome, 'Consumidor final') LIKE @like)
                  AND (@status IS NULL OR v.status = @status)
                ORDER BY v.data_venda DESC";
            var lista = new List<Venda>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@inicio", inicio.Date);
            cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1));
            cmd.Parameters.AddWithValue("@cliente", cliente ?? "");
            cmd.Parameters.AddWithValue("@like", $"%{cliente}%");
            cmd.Parameters.AddWithValue("@status", DbHelper.Valor(status));
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new Venda
                {
                    IdVenda = DbHelper.Int(r, "id_venda"),
                    IdCliente = DbHelper.IntNull(r, "id_cliente"),
                    Cliente = DbHelper.Str(r, "cliente"),
                    IdUsuario = DbHelper.Int(r, "id_usuario"),
                    Vendedor = DbHelper.Str(r, "vendedor"),
                    DataVenda = DbHelper.Data(r, "data_venda"),
                    FormaPagamento = DbHelper.Str(r, "forma_pagamento"),
                    Subtotal = DbHelper.Dec(r, "subtotal"),
                    Desconto = DbHelper.Dec(r, "desconto"),
                    ValorTotal = DbHelper.Dec(r, "valor_total"),
                    Status = DbHelper.Str(r, "status")
                });
            return lista;
        }

        public DataTable ListarItens(int idVenda) =>
            DbHelper.Consultar(@"
                SELECT p.nome AS Produto, i.quantidade AS Qtd, i.preco_unitario AS PrecoUnitario,
                       i.desconto_item AS Desconto, i.subtotal AS Subtotal
                FROM itens_venda i JOIN produtos p ON p.id_produto = i.id_produto
                WHERE i.id_venda = @id ORDER BY p.nome",
                new MySqlParameter("@id", idVenda));

        // ------------------------- RELATÓRIOS -------------------------

        private static MySqlParameter[] Periodo(DateTime inicio, DateTime fim) => new[]
        {
            new MySqlParameter("@inicio", inicio.Date),
            new MySqlParameter("@fim", fim.Date.AddDays(1))
        };

        public DataTable RelatorioPorDia(DateTime inicio, DateTime fim) =>
            DbHelper.Consultar(@"
                SELECT DATE(data_venda) AS Data, COUNT(*) AS QtdVendas,
                       SUM(subtotal) AS Subtotal, SUM(desconto) AS Descontos, SUM(valor_total) AS Total,
                       ROUND(AVG(valor_total), 2) AS TicketMedio
                FROM vendas
                WHERE status = 'CONCLUIDA' AND data_venda >= @inicio AND data_venda < @fim
                GROUP BY DATE(data_venda) ORDER BY Data", Periodo(inicio, fim));

        public DataTable RelatorioPorProduto(DateTime inicio, DateTime fim) =>
            DbHelper.Consultar(@"
                SELECT p.nome AS Produto, c.nome AS Categoria, SUM(i.quantidade) AS QtdVendida,
                       SUM(i.subtotal) AS Faturamento,
                       SUM(i.subtotal - i.quantidade * p.preco_custo) AS LucroBruto
                FROM itens_venda i
                JOIN vendas v     ON v.id_venda = i.id_venda
                JOIN produtos p   ON p.id_produto = i.id_produto
                JOIN categorias c ON c.id_categoria = p.id_categoria
                WHERE v.status = 'CONCLUIDA' AND v.data_venda >= @inicio AND v.data_venda < @fim
                GROUP BY p.id_produto, p.nome, c.nome ORDER BY Faturamento DESC", Periodo(inicio, fim));

        public DataTable RelatorioPorCategoria(DateTime inicio, DateTime fim) =>
            DbHelper.Consultar(@"
                SELECT c.nome AS Categoria, SUM(i.quantidade) AS QtdVendida, SUM(i.subtotal) AS Faturamento
                FROM itens_venda i
                JOIN vendas v     ON v.id_venda = i.id_venda
                JOIN produtos p   ON p.id_produto = i.id_produto
                JOIN categorias c ON c.id_categoria = p.id_categoria
                WHERE v.status = 'CONCLUIDA' AND v.data_venda >= @inicio AND v.data_venda < @fim
                GROUP BY c.id_categoria, c.nome ORDER BY Faturamento DESC", Periodo(inicio, fim));

        public DataTable RelatorioPorPagamento(DateTime inicio, DateTime fim) =>
            DbHelper.Consultar(@"
                SELECT forma_pagamento AS FormaPagamento, COUNT(*) AS QtdVendas, SUM(valor_total) AS Total
                FROM vendas
                WHERE status = 'CONCLUIDA' AND data_venda >= @inicio AND data_venda < @fim
                GROUP BY forma_pagamento ORDER BY Total DESC", Periodo(inicio, fim));

        public DataTable RelatorioPorVendedor(DateTime inicio, DateTime fim) =>
            DbHelper.Consultar(@"
                SELECT u.nome AS Vendedor, COUNT(*) AS QtdVendas, SUM(v.valor_total) AS Total
                FROM vendas v JOIN usuarios u ON u.id_usuario = v.id_usuario
                WHERE v.status = 'CONCLUIDA' AND v.data_venda >= @inicio AND v.data_venda < @fim
                GROUP BY u.id_usuario, u.nome ORDER BY Total DESC", Periodo(inicio, fim));
    }
}
