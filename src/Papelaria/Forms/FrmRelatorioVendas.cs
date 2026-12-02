using System.Data;
using Papelaria.Controls;
using Papelaria.DAO;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Relatórios de vendas agrupados, com gráfico e exportação para Excel/PDF.</summary>
    public class FrmRelatorioVendas : Form
    {
        private readonly VendaDAO _dao = new();
        private readonly DataGridView _grid = Tema.Grid();
        private readonly GraficoBarras _grafico = new() { Dock = DockStyle.Fill };
        private readonly DateTimePicker _dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly DateTimePicker _dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly ComboBox _cmbTipo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(6, 6, 6, 0) };
        private readonly Label _lblResumo = new() { AutoSize = true, Font = Tema.FonteNegrito, Margin = new Padding(16, 12, 0, 0) };

        // tipo de relatório -> (consulta, coluna do rótulo no gráfico, coluna de valor)
        private readonly Dictionary<string, (Func<DateTime, DateTime, DataTable> consulta, string rotulo, string valor)> _relatorios;

        public FrmRelatorioVendas()
        {
            _relatorios = new()
            {
                ["Vendas por dia"] = (_dao.RelatorioPorDia, "Data", "Total"),
                ["Vendas por produto"] = (_dao.RelatorioPorProduto, "Produto", "Faturamento"),
                ["Vendas por categoria"] = (_dao.RelatorioPorCategoria, "Categoria", "Faturamento"),
                ["Vendas por forma de pagamento"] = (_dao.RelatorioPorPagamento, "FormaPagamento", "Total"),
                ["Vendas por vendedor"] = (_dao.RelatorioPorVendedor, "Vendedor", "Total")
            };

            Text = "Relatório de Vendas";
            Size = new Size(1150, 740);
            Tema.Aplicar(this);

            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 4, 6, 0) };
            var btnGerar = Tema.Botao("Gerar", Tema.Primaria, 90);
            _cmbTipo.Items.AddRange(_relatorios.Keys.ToArray());
            _cmbTipo.SelectedIndex = 0;
            _dtInicio.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
            barra.Controls.AddRange(new Control[] { Tema.Rotulo("Relatório:"), _cmbTipo, Tema.Rotulo("De:"), _dtInicio,
                Tema.Rotulo("Até:"), _dtFim, btnGerar });
            btnGerar.Click += (s, e) => Gerar();
            _cmbTipo.SelectedIndexChanged += (s, e) => Gerar();

            var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(6), BackColor = Tema.Painel };
            var btnExcel = Tema.Botao("Exportar Excel", Tema.Sucesso, 140);
            var btnPdf = Tema.Botao("Exportar PDF", Tema.PrimariaEscura, 130);
            botoes.Controls.AddRange(new Control[] { btnExcel, btnPdf, _lblResumo });
            btnExcel.Click += (s, e) => Exportador.ParaExcel(_grid, "relatorio_vendas");
            btnPdf.Click += (s, e) => Exportador.ParaPdf(_grid, "Relatório - " + _cmbTipo.SelectedItem,
                $"Período: {_dtInicio.Value:dd/MM/yyyy} a {_dtFim.Value:dd/MM/yyyy}");

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            split.Panel1.Padding = new Padding(8, 0, 8, 4);
            split.Panel2.Padding = new Padding(8, 4, 8, 4);
            split.Panel1.Controls.Add(_grafico);
            split.Panel2.Controls.Add(_grid);

            Controls.Add(split);
            Controls.Add(barra);
            Controls.Add(Tema.Titulo("Relatório de Vendas"));
            Controls.Add(botoes);
            split.BringToFront();

            Load += (s, e) => { split.SplitterDistance = (int)(split.Height * 0.45); Gerar(); };
        }

        private void Gerar()
        {
            try
            {
                if (_dtInicio.Value.Date > _dtFim.Value.Date)
                    throw new RegraNegocioException("A data inicial não pode ser maior que a final.");

                var (consulta, colRotulo, colValor) = _relatorios[_cmbTipo.SelectedItem.ToString()];
                var dt = consulta(_dtInicio.Value, _dtFim.Value);
                _grid.DataSource = dt;

                _grafico.Titulo = _cmbTipo.SelectedItem + " (R$)";
                _grafico.DefinirDados(dt.Rows.Cast<DataRow>().Take(12).Select(r =>
                {
                    string rotulo = r[colRotulo] is DateTime d ? d.ToString("dd/MM") : r[colRotulo].ToString();
                    if (rotulo.Length > 18) rotulo = rotulo[..17] + "…";
                    return (rotulo, r[colValor] is DBNull ? 0m : Convert.ToDecimal(r[colValor]));
                }));

                decimal total = dt.Rows.Cast<DataRow>().Sum(r => r[colValor] is DBNull ? 0m : Convert.ToDecimal(r[colValor]));
                _lblResumo.Text = $"{dt.Rows.Count} linha(s)  •  Total no período: {total:C2}";
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
