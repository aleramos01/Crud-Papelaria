using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>
    /// Controle de estoque: posição atual (com filtro de estoque baixo),
    /// movimentação manual de entrada/saída e histórico de movimentações.
    /// </summary>
    public class FrmEstoque : Form
    {
        private readonly ProdutoDAO _produtoDao = new();
        private readonly CategoriaDAO _categoriaDao = new();
        private readonly EstoqueDAO _estoqueDao = new();

        // Aba posição
        private readonly DataGridView _gridPosicao = Tema.Grid();
        private readonly TextBox _txtFiltro = new() { Width = 220, Margin = new Padding(6, 6, 6, 0), PlaceholderText = "produto ou código" };
        private readonly ComboBox _cmbCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(6, 6, 6, 0) };
        private readonly CheckBox _chkBaixo = new() { Text = "Somente estoque baixo", AutoSize = true, Margin = new Padding(10, 9, 0, 0) };

        // Movimentação
        private readonly ComboBox _cmbProduto = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300, Margin = new Padding(6, 6, 6, 0) };
        private readonly RadioButton _rbEntrada = new() { Text = "Entrada", Checked = true, AutoSize = true, Margin = new Padding(10, 8, 0, 0) };
        private readonly RadioButton _rbSaida = new() { Text = "Saída", AutoSize = true, Margin = new Padding(10, 8, 0, 0) };
        private readonly NumericUpDown _numQtd = new() { Minimum = 1, Maximum = 100000, Value = 1, Width = 80, Margin = new Padding(6, 6, 6, 0) };
        private readonly TextBox _txtMotivo = new() { Width = 260, MaxLength = 150, Margin = new Padding(6, 6, 6, 0), PlaceholderText = "ex.: ajuste de inventário, avaria" };

        // Aba histórico
        private readonly DataGridView _gridHistorico = Tema.Grid();
        private readonly DateTimePicker _dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly DateTimePicker _dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(6, 6, 6, 0) };
        private readonly ComboBox _cmbTipo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Margin = new Padding(6, 6, 6, 0) };

        public FrmEstoque()
        {
            Text = "Controle de Estoque";
            Size = new Size(1150, 700);
            Tema.Aplicar(this);

            var abas = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
            abas.TabPages.Add(CriarAbaPosicao());
            abas.TabPages.Add(CriarAbaHistorico());

            Controls.Add(abas);
            Controls.Add(CriarPainelMovimentacao());
            Controls.Add(Tema.Titulo("Controle de Estoque"));
            abas.BringToFront();

            Load += (s, e) =>
            {
                try
                {
                    var categorias = new List<Categoria> { new() { Nome = "(Todas)" } };
                    categorias.AddRange(_categoriaDao.Listar());
                    _cmbCategoria.DataSource = categorias;
                    _cmbCategoria.DisplayMember = "Nome";
                    _cmbCategoria.ValueMember = "IdCategoria";
                    _cmbTipo.Items.AddRange(new object[] { "(Todos)", "ENTRADA", "SAIDA" });
                    _cmbTipo.SelectedIndex = 0;
                    _dtInicio.Value = DateTime.Today.AddDays(-30);
                    CarregarProdutosMovimentacao();
                    CarregarPosicao();
                    CarregarHistorico();
                }
                catch (Exception ex) { Mensagem.Erro(ex); }
            };
        }

        /// <summary>Abre a tela já com o filtro de estoque baixo marcado.</summary>
        public FrmEstoque SomenteEstoqueBaixo()
        {
            _chkBaixo.Checked = true;
            return this;
        }

        private TabPage CriarAbaPosicao()
        {
            var aba = new TabPage("Posição de estoque") { BackColor = Tema.Fundo };
            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(4) };
            var btnBuscar = Tema.Botao("Pesquisar", Tema.Primaria, 100);
            barra.Controls.AddRange(new Control[] { Tema.Rotulo("Pesquisar:"), _txtFiltro, Tema.Rotulo("Categoria:"), _cmbCategoria, _chkBaixo, btnBuscar });
            btnBuscar.Click += (s, e) => CarregarPosicao();
            _txtFiltro.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CarregarPosicao(); } };
            _cmbCategoria.SelectedIndexChanged += (s, e) => CarregarPosicao();
            _chkBaixo.CheckedChanged += (s, e) => CarregarPosicao();

            Tema.DefinirColunas(_gridPosicao, "IdProduto", "Nome", "Categoria", "Quantidade", "EstoqueMinimo", "Localizacao", "Unidade", "PrecoCusto");
            _gridPosicao.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && _gridPosicao.Rows[e.RowIndex].DataBoundItem is Produto p && p.EstoqueBaixo)
                    e.CellStyle.ForeColor = Tema.Perigo;
            };
            // clicar em um produto já o seleciona para movimentação
            _gridPosicao.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && _gridPosicao.Rows[e.RowIndex].DataBoundItem is Produto p)
                    _cmbProduto.SelectedValue = p.IdProduto;
            };

            aba.Controls.Add(_gridPosicao);
            aba.Controls.Add(barra);
            _gridPosicao.BringToFront();
            return aba;
        }

        private TabPage CriarAbaHistorico()
        {
            var aba = new TabPage("Histórico de movimentações") { BackColor = Tema.Fundo };
            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(4) };
            var btnBuscar = Tema.Botao("Filtrar", Tema.Primaria, 100);
            barra.Controls.AddRange(new Control[] { Tema.Rotulo("De:"), _dtInicio, Tema.Rotulo("Até:"), _dtFim, Tema.Rotulo("Tipo:"), _cmbTipo, btnBuscar });
            btnBuscar.Click += (s, e) => CarregarHistorico();

            Tema.DefinirColunas(_gridHistorico, "DataMovimentacao", "Produto", "Tipo", "Quantidade", "Motivo", "Usuario", "IdVenda", "IdPedido");
            _gridHistorico.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && _gridHistorico.Rows[e.RowIndex].DataBoundItem is MovimentacaoEstoque m)
                    e.CellStyle.ForeColor = m.Tipo == TipoMovimentacao.ENTRADA ? Tema.Sucesso : Tema.Perigo;
            };

            aba.Controls.Add(_gridHistorico);
            aba.Controls.Add(barra);
            _gridHistorico.BringToFront();
            return aba;
        }

        private Control CriarPainelMovimentacao()
        {
            var grupo = new GroupBox
            {
                Text = "Movimentar estoque (entrada / saída manual)",
                Dock = DockStyle.Bottom, Height = 80, BackColor = Tema.Painel, Padding = new Padding(6)
            };
            var fluxo = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            var btn = Tema.Botao("Registrar", Tema.Sucesso, 110);
            btn.Enabled = Sessao.PodeGerenciarEstoque;
            fluxo.Controls.AddRange(new Control[]
            {
                Tema.Rotulo("Produto:"), _cmbProduto, _rbEntrada, _rbSaida,
                Tema.Rotulo("Qtd:"), _numQtd, Tema.Rotulo("Motivo:"), _txtMotivo, btn
            });
            btn.Click += (s, e) => RegistrarMovimentacao();
            grupo.Controls.Add(fluxo);
            return grupo;
        }

        private void CarregarProdutosMovimentacao()
        {
            _cmbProduto.DataSource = _produtoDao.Listar(somenteAtivos: true);
            _cmbProduto.DisplayMember = "Nome";
            _cmbProduto.ValueMember = "IdProduto";
        }

        private void CarregarPosicao()
        {
            try
            {
                int? cat = _cmbCategoria.SelectedValue is int id && id > 0 ? id : null;
                _gridPosicao.DataSource = _produtoDao.Listar(_txtFiltro.Text.Trim(), cat, _chkBaixo.Checked);
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void CarregarHistorico()
        {
            try
            {
                string tipo = _cmbTipo.SelectedIndex > 0 ? _cmbTipo.SelectedItem.ToString() : null;
                _gridHistorico.DataSource = _estoqueDao.ListarMovimentacoes(_dtInicio.Value, _dtFim.Value, null, tipo);
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void RegistrarMovimentacao()
        {
            try
            {
                if (_cmbProduto.SelectedItem is not Produto p) throw new RegraNegocioException("Selecione o produto.");
                Validador.Obrigatorio(_txtMotivo.Text, "Motivo");
                var tipo = _rbEntrada.Checked ? TipoMovimentacao.ENTRADA : TipoMovimentacao.SAIDA;
                int qtd = (int)_numQtd.Value;

                if (!Mensagem.Confirmar($"Confirmar {tipo} de {qtd} unidade(s) de \"{p.Nome}\"?")) return;

                _estoqueDao.RegistrarMovimentacao(p.IdProduto, tipo, qtd, _txtMotivo.Text.Trim(), Sessao.IdUsuario);
                _txtMotivo.Clear();
                _numQtd.Value = 1;
                CarregarPosicao();
                CarregarHistorico();
                Mensagem.Info("Movimentação registrada com sucesso.");
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
