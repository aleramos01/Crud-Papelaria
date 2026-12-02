using System.Data;
using MySql.Data.MySqlClient;
using Papelaria.Database;

namespace Papelaria.DAO
{
    /// <summary>Indicadores exibidos na tela principal.</summary>
    public class DashboardDAO
    {
        public class Indicadores
        {
            public decimal VendasHoje { get; set; }
            public int QtdVendasHoje { get; set; }
            public decimal VendasMes { get; set; }
            public decimal TicketMedioMes { get; set; }
            public int ProdutosAtivos { get; set; }
            public int EstoqueBaixo { get; set; }
            public int Clientes { get; set; }
            public int PedidosAbertos { get; set; }
        }

        public Indicadores ObterIndicadores()
        {
            const string sql = @"
                SELECT
                  (SELECT COALESCE(SUM(valor_total),0) FROM vendas WHERE status='CONCLUIDA' AND DATE(data_venda) = CURDATE()) AS vendas_hoje,
                  (SELECT COUNT(*) FROM vendas WHERE status='CONCLUIDA' AND DATE(data_venda) = CURDATE()) AS qtd_hoje,
                  (SELECT COALESCE(SUM(valor_total),0) FROM vendas WHERE status='CONCLUIDA'
                      AND data_venda >= DATE_FORMAT(CURDATE(), '%Y-%m-01')) AS vendas_mes,
                  (SELECT COALESCE(AVG(valor_total),0) FROM vendas WHERE status='CONCLUIDA'
                      AND data_venda >= DATE_FORMAT(CURDATE(), '%Y-%m-01')) AS ticket_mes,
                  (SELECT COUNT(*) FROM produtos WHERE ativo = 1) AS produtos,
                  (SELECT COUNT(*) FROM vw_estoque_baixo) AS estoque_baixo,
                  (SELECT COUNT(*) FROM clientes WHERE ativo = 1) AS clientes,
                  (SELECT COUNT(*) FROM pedidos_compra WHERE status = 'ABERTO') AS pedidos_abertos";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            using var r = cmd.ExecuteReader();
            r.Read();
            return new Indicadores
            {
                VendasHoje = DbHelper.Dec(r, "vendas_hoje"),
                QtdVendasHoje = DbHelper.Int(r, "qtd_hoje"),
                VendasMes = DbHelper.Dec(r, "vendas_mes"),
                TicketMedioMes = DbHelper.Dec(r, "ticket_mes"),
                ProdutosAtivos = DbHelper.Int(r, "produtos"),
                EstoqueBaixo = DbHelper.Int(r, "estoque_baixo"),
                Clientes = DbHelper.Int(r, "clientes"),
                PedidosAbertos = DbHelper.Int(r, "pedidos_abertos")
            };
        }

        /// <summary>Total vendido em cada um dos últimos N dias (inclui dias sem venda com zero).</summary>
        public List<(DateTime dia, decimal total)> VendasUltimosDias(int dias)
        {
            var dt = DbHelper.Consultar(@"
                SELECT DATE(data_venda) AS dia, SUM(valor_total) AS total
                FROM vendas
                WHERE status = 'CONCLUIDA' AND data_venda >= @inicio
                GROUP BY DATE(data_venda)",
                new MySqlParameter("@inicio", DateTime.Today.AddDays(-(dias - 1))));

            var mapa = dt.Rows.Cast<DataRow>()
                .ToDictionary(r => Convert.ToDateTime(r["dia"]).Date, r => Convert.ToDecimal(r["total"]));
            var resultado = new List<(DateTime, decimal)>();
            for (int i = dias - 1; i >= 0; i--)
            {
                var d = DateTime.Today.AddDays(-i);
                resultado.Add((d, mapa.TryGetValue(d, out var v) ? v : 0m));
            }
            return resultado;
        }

        /// <summary>Top produtos mais vendidos (quantidade) nos últimos 30 dias.</summary>
        public DataTable TopProdutos(int limite = 5) =>
            DbHelper.Consultar(@"
                SELECT p.nome AS Produto, SUM(i.quantidade) AS Qtd, SUM(i.subtotal) AS Total
                FROM itens_venda i
                JOIN vendas v   ON v.id_venda = i.id_venda
                JOIN produtos p ON p.id_produto = i.id_produto
                WHERE v.status = 'CONCLUIDA' AND v.data_venda >= DATE_SUB(CURDATE(), INTERVAL 30 DAY)
                GROUP BY p.id_produto, p.nome
                ORDER BY Total DESC
                LIMIT @lim", new MySqlParameter("@lim", limite));
    }
}
