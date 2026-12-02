using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Histórico de vendas com filtros, itens da venda selecionada e cancelamento.</summary>
    public class FrmHistoricoVendas : Form
    {
        private readonly VendaDAO _dao = new();
        private readonly DataGridView _gridVendas = Tema.Grid();
        private readonly DataGridView _gridItens = Tema.Grid();
        private readonly DateTimePicker _dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly DateTimePicker _dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly TextBox _txtCliente = new() { Width = 200, Margin = new Padding(6, 6, 6, 0), PlaceholderText = "nome do cliente" };
        private readonly ComboBox _cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Margin = new Padding(6, 6, 6, 0) };
        private readonly Label _lblResumo = new() { AutoSize = true, Font = Tema.FonteNegrito, Margin = new Padding(16, 12, 0, 0) };

        public FrmHistoricoVendas()
        {
            Text = "Histórico de Vendas";
            Size = new Size(1150, 720);
            Tema.Aplicar(this);

            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 4, 6, 0) };
            var btnFiltrar = Tema.Botao("Filtrar", Tema.Primaria, 90);
            _cmbStatus.Items.AddRange(new object[] { "(Todos)", "CONCLUIDA", "CANCELADA" });
            _cmbStatus.SelectedIndex = 0;
            _dtInicio.Value = DateTime.Today.AddDays(-30);
            barra.Controls.AddRange(new Control[] { Tema.Rotulo("De:"), _dtInicio, Tema.Rotulo("Até:"), _dtFim,
                Tema.Rotulo("Cliente:"), _txtCliente, Tema.Rotulo("Status:"), _cmbStatus, btnFiltrar });
            btnFiltrar.Click += (s, e) => Carregar();

            var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(6), BackColor = Tema.Painel };
            var btnCancelar = Tema.Botao("Cancelar venda", Tema.Perigo, 150);
            var btnExcel = Tema.Botao("Exportar Excel", Tema.Sucesso, 140);
            var btnPdf = Tema.Botao("Exportar PDF", Tema.PrimariaEscura, 130);
            btnCancelar.Visible = Sessao.EhAdmin; // somente administradores cancelam vendas
            botoes.Controls.AddRange(new Control[] { btnCancelar, btnExcel, btnPdf, _lblResumo });
            btnCancelar.Click += (s, e) => CancelarVenda();
            btnExcel.Click += (s, e) => Exportador.ParaExcel(_gridVendas, "historico_vendas");
            btnPdf.Click += (s, e) => Exportador.ParaPdf(_gridVendas, "Histórico de Vendas",
                $"Período: {_dtInicio.Value:dd/MM/yyyy} a {_dtFim.Value:dd/MM/yyyy}");

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Panel1MinSize = 150, Panel2MinSize = 120 };
            split.Panel1.Padding = new Padding(8, 0, 8, 4);
            split.Panel2.Padding = new Padding(8, 4, 8, 4);
            split.Panel1.Controls.Add(_gridVendas);
            var lblItens = new Label { Text = "Itens da venda selecionada", Dock = DockStyle.Top, Height = 22, Font = Tema.FonteNegrito };
            split.Panel2.Controls.Add(_gridItens);
            split.Panel2.Controls.Add(lblItens);
            _gridItens.BringToFront();

            Tema.DefinirColunas(_gridVendas, "IdVenda", "DataVenda", "Cliente", "Vendedor", "FormaPagamento", "Subtotal", "Desconto", "ValorTotal", "Status");
            _gridVendas.SelectionChanged += (s, e) => CarregarItens();
            _gridVendas.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && _gridVendas.Rows[e.RowIndex].DataBoundItem is Venda v && v.Status == "CANCELADA")
                    e.CellStyle.ForeColor = Tema.Perigo;
            };

            Controls.Add(split);
            Controls.Add(barra);
            Controls.Add(Tema.Titulo("Histórico de Vendas"));
            Controls.Add(botoes);
            split.BringToFront();

            Load += (s, e) => { split.SplitterDistance = (int)(split.Height * 0.6); Carregar(); };
        }

        private void Carregar()
        {
            try
            {
                string status = _cmbStatus.SelectedIndex > 0 ? _cmbStatus.SelectedItem.ToString() : null;
                var vendas = _dao.Listar(_dtInicio.Value, _dtFim.Value, _txtCliente.Text.Trim(), status);
                _gridVendas.DataSource = vendas;
                var concluidas = vendas.Where(v => v.Status == "CONCLUIDA").ToList();
                _lblResumo.Text = $"{concluidas.Count} venda(s) concluída(s)  •  Total: {concluidas.Sum(v => v.ValorTotal):C2}";
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void CarregarItens()
        {
            try
            {
                _gridItens.DataSource = _gridVendas.CurrentRow?.DataBoundItem is Venda v ? _dao.ListarItens(v.IdVenda) : null;
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void CancelarVenda()
        {
            if (_gridVendas.CurrentRow?.DataBoundItem is not Venda v) return;
            if (!Mensagem.Confirmar($"Cancelar a venda #{v.IdVenda} ({v.ValorTotal:C2})?\nOs itens voltarão para o estoque.")) return;
            try
            {
                _dao.Cancelar(v.IdVenda, Sessao.IdUsuario);
                Carregar();
                Mensagem.Info("Venda cancelada e estoque devolvido.");
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
