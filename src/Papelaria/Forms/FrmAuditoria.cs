using Papelaria.DAO;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Consulta da auditoria de operações (somente administradores).</summary>
    public class FrmAuditoria : Form
    {
        private readonly AuditoriaDAO _dao = new();
        private readonly DataGridView _grid = Tema.Grid();
        private readonly DateTimePicker _dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly DateTimePicker _dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly TextBox _txtFiltro = new() { Width = 220, Margin = new Padding(6, 6, 6, 0), PlaceholderText = "ação, tabela, usuário..." };

        public FrmAuditoria()
        {
            Text = "Auditoria de Operações";
            Size = new Size(1100, 650);
            Tema.Aplicar(this);

            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 4, 6, 0) };
            var btn = Tema.Botao("Filtrar", Tema.Primaria, 90);
            var btnExcel = Tema.Botao("Exportar Excel", Tema.Sucesso, 140);
            _dtInicio.Value = DateTime.Today.AddDays(-7);
            barra.Controls.AddRange(new Control[] { Tema.Rotulo("De:"), _dtInicio, Tema.Rotulo("Até:"), _dtFim, _txtFiltro, btn, btnExcel });
            btn.Click += (s, e) => Carregar();
            btnExcel.Click += (s, e) => Exportador.ParaExcel(_grid, "auditoria");

            var painel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            painel.Controls.Add(_grid);
            Controls.Add(painel);
            Controls.Add(barra);
            Controls.Add(Tema.Titulo("Auditoria de Operações"));
            painel.BringToFront();

            Load += (s, e) => Carregar();
        }

        private void Carregar()
        {
            try
            {
                _grid.DataSource = _dao.Listar(_dtInicio.Value, _dtFim.Value, _txtFiltro.Text.Trim());
                if (_grid.Columns.Contains("Detalhes")) _grid.Columns["Detalhes"].FillWeight = 250;
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
