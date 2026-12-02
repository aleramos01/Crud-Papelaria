using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>
    /// Registro de venda (PDV). O total é recalculado automaticamente a cada alteração
    /// do carrinho/desconto e, ao finalizar, a venda é gravada em transação com baixa no estoque.
    /// </summary>
    public class FrmVenda : Form
    {
        private readonly ProdutoDAO _produtoDao = new();
        private readonly ClienteDAO _clienteDao = new();
        private readonly CategoriaDAO _categoriaDao = new();
        private readonly VendaDAO _vendaDao = new();

        private readonly BindingList<ItemVenda> _carrinho = new();

        private readonly DataGridView _gridProdutos = Tema.Grid();
        private readonly DataGridView _gridCarrinho = Tema.Grid();
        private readonly TextBox _txtBusca = new() { Width = 240, Margin = new Padding(6, 6, 6, 0), PlaceholderText = "nome ou código de barras" };
        private readonly ComboBox _cmbCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, Margin = new Padding(6, 6, 6, 0) };
        private readonly NumericUpDown _numQtd = new() { Minimum = 1, Maximum = 10000, Value = 1, Width = 70, Margin = new Padding(6, 6, 6, 0) };
        private readonly ComboBox _cmbCliente = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
        private readonly ComboBox _cmbPagamento = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        private readonly TextBox _txtDesconto = new() { Width = 110, Text = "0,00", TextAlign = HorizontalAlignment.Right };
        private readonly Label _lblSubtotal = new() { AutoSize = true, Font = Tema.FonteNegrito };
        private readonly Label _lblTotal = new() { AutoSize = true, Font = Tema.FonteGrande, ForeColor = Tema.Sucesso };

        public FrmVenda()
        {
            Text = "Registro de Venda";
            Size = new Size(1280, 760);
            MinimumSize = new Size(1100, 640);
            Tema.Aplicar(this);

            var esquerda = CriarPainelProdutos();
            var direita = CriarPainelCarrinho();
            Controls.Add(esquerda);
            Controls.Add(direita);
            Controls.Add(Tema.Titulo($"Nova venda  •  Vendedor: {Sessao.UsuarioLogado?.Nome}"));
            esquerda.BringToFront();

            _carrinho.ListChanged += (s, e) => AtualizarTotais();
            _txtDesconto.TextChanged += (s, e) => AtualizarTotais();

            Load += (s, e) =>
            {
                try
                {
                    var categorias = new List<Categoria> { new() { Nome = "(Todas)" } };
                    categorias.AddRange(_categoriaDao.Listar());
                    _cmbCategoria.DataSource = categorias;
                    _cmbCategoria.DisplayMember = "Nome";
                    _cmbCategoria.ValueMember = "IdCategoria";

                    var clientes = new List<Cliente> { new() { IdCliente = 0, Nome = "Consumidor final" } };
                    clientes.AddRange(_clienteDao.Listar(somenteAtivos: true));
                    _cmbCliente.DataSource = clientes;
                    _cmbCliente.DisplayMember = "Nome";

                    _cmbPagamento.Items.AddRange(new object[] { "PIX", "DINHEIRO", "CARTAO_DEBITO", "CARTAO_CREDITO" });
                    _cmbPagamento.SelectedIndex = 0;

                    CarregarProdutos();
                    AtualizarTotais();
                    _txtBusca.Focus();
                }
                catch (Exception ex) { Mensagem.Erro(ex); }
            };
        }

        private Control CriarPainelProdutos()
        {
            var grupo = new GroupBox { Text = "Produtos disponíveis", Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Tema.Painel };

            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42 };
            var btnBuscar = Tema.Botao("Buscar", Tema.Primaria, 90);
            barra.Controls.AddRange(new Control[] { _txtBusca, Tema.Rotulo("Categoria:"), _cmbCategoria, btnBuscar });
            btnBuscar.Click += (s, e) => CarregarProdutos();
            _txtBusca.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                CarregarProdutos();
                // leitor de código de barras: se achou exatamente 1 produto, adiciona direto
                if (_gridProdutos.Rows.Count == 1) AdicionarSelecionado();
            };
            _cmbCategoria.SelectedIndexChanged += (s, e) => CarregarProdutos();

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(0, 4, 0, 0) };
            var btnAdicionar = Tema.Botao("Adicionar ao carrinho", Tema.Sucesso, 220);
            rodape.Controls.AddRange(new Control[] { Tema.Rotulo("Quantidade:"), _numQtd, btnAdicionar,
                new Label { Text = "Dica: duplo clique no produto também adiciona.", AutoSize = true, ForeColor = Tema.Neutro, Margin = new Padding(10, 12, 0, 0) } });
            btnAdicionar.Click += (s, e) => AdicionarSelecionado();

            Tema.DefinirColunas(_gridProdutos, "Nome", "Categoria", "PrecoVenda", "DescontoPromocao", "PrecoFinal", "Quantidade");
            _gridProdutos.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) AdicionarSelecionado(); };
            _gridProdutos.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _gridProdutos.Rows[e.RowIndex].DataBoundItem is not Produto p) return;
                if (p.DescontoPromocao > 0) e.CellStyle.ForeColor = Tema.Alerta;
                if (p.Quantidade == 0) e.CellStyle.ForeColor = Color.Gray;
            };

            grupo.Controls.Add(_gridProdutos);
            grupo.Controls.Add(barra);
            grupo.Controls.Add(rodape);
            _gridProdutos.BringToFront();

            var wrapper = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 4, 8) };
            wrapper.Controls.Add(grupo);
            return wrapper;
        }

        private Control CriarPainelCarrinho()
        {
            var grupo = new GroupBox { Text = "Carrinho", Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Tema.Painel };

            Tema.DefinirColunas(_gridCarrinho, "Produto", "Quantidade", "PrecoTabela", "PrecoUnitario", "DescontoItem", "Subtotal");
            _gridCarrinho.DataSource = _carrinho;

            var btnRemover = Tema.Botao("Remover item", Tema.Perigo, 130);
            btnRemover.Click += (s, e) =>
            {
                if (_gridCarrinho.CurrentRow?.DataBoundItem is ItemVenda i) _carrinho.Remove(i);
            };

            var tabela = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 250, ColumnCount = 2, Padding = new Padding(0, 6, 0, 0) };
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            void Linha(string rotulo, Control c)
            {
                tabela.Controls.Add(new Label { Text = rotulo, AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
                c.Margin = new Padding(0, 4, 0, 0);
                tabela.Controls.Add(c);
            }
            Linha("", btnRemover);
            Linha("Cliente:", _cmbCliente);
            Linha("Pagamento:", _cmbPagamento);
            Linha("Desconto (R$):", _txtDesconto);
            Linha("Subtotal:", _lblSubtotal);
            Linha("TOTAL:", _lblTotal);

            var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft };
            var btnFinalizar = Tema.Botao("Finalizar venda (F10)", Tema.Sucesso, 200);
            var btnCancelar = Tema.Botao("Limpar", Tema.Neutro, 100);
            btnFinalizar.Height = 42;
            btnCancelar.Height = 42;
            botoes.Controls.AddRange(new Control[] { btnFinalizar, btnCancelar });
            btnFinalizar.Click += (s, e) => Finalizar();
            btnCancelar.Click += (s, e) =>
            {
                if (_carrinho.Count == 0 || Mensagem.Confirmar("Descartar os itens do carrinho?")) LimparVenda();
            };
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.F10) Finalizar(); };

            grupo.Controls.Add(_gridCarrinho);
            grupo.Controls.Add(tabela);
            grupo.Controls.Add(botoes);
            _gridCarrinho.BringToFront();

            var wrapper = new Panel { Dock = DockStyle.Right, Width = 560, Padding = new Padding(4, 0, 8, 8) };
            wrapper.Controls.Add(grupo);
            return wrapper;
        }

        private void CarregarProdutos()
        {
            try
            {
                int? cat = _cmbCategoria.SelectedValue is int id && id > 0 ? id : null;
                _gridProdutos.DataSource = _produtoDao.Listar(_txtBusca.Text.Trim(), cat, somenteAtivos: true);
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void AdicionarSelecionado()
        {
            if (_gridProdutos.CurrentRow?.DataBoundItem is not Produto p) return;
            int qtd = (int)_numQtd.Value;
            var existente = _carrinho.FirstOrDefault(i => i.IdProduto == p.IdProduto);
            int total = qtd + (existente?.Quantidade ?? 0);

            if (total > p.Quantidade)
            {
                Mensagem.Aviso($"Estoque insuficiente para \"{p.Nome}\".\nDisponível: {p.Quantidade}  •  No carrinho: {existente?.Quantidade ?? 0}");
                return;
            }

            if (existente != null)
            {
                existente.Quantidade = total;
                _carrinho.ResetBindings();
            }
            else
            {
                _carrinho.Add(new ItemVenda
                {
                    IdProduto = p.IdProduto,
                    Produto = p.Nome,
                    Quantidade = qtd,
                    PrecoTabela = p.PrecoVenda,
                    PrecoUnitario = p.PrecoFinal
                });
            }
            _numQtd.Value = 1;
            _txtBusca.SelectAll();
            _txtBusca.Focus();
        }

        /// <summary>Cálculo automático do subtotal e do total da venda.</summary>
        private void AtualizarTotais()
        {
            decimal subtotal = _carrinho.Sum(i => i.Subtotal);
            decimal.TryParse(_txtDesconto.Text, System.Globalization.NumberStyles.Number,
                             new System.Globalization.CultureInfo("pt-BR"), out var desconto);
            desconto = Math.Clamp(desconto, 0, subtotal);
            _lblSubtotal.Text = $"{subtotal:C2}   ({_carrinho.Sum(i => i.Quantidade)} itens)";
            _lblTotal.Text = (subtotal - desconto).ToString("C2");
        }

        private void Finalizar()
        {
            try
            {
                if (_carrinho.Count == 0) throw new RegraNegocioException("O carrinho está vazio.");
                decimal desconto = Validador.Decimal(_txtDesconto.Text, "Desconto");
                decimal subtotal = _carrinho.Sum(i => i.Subtotal);
                if (desconto > subtotal) throw new RegraNegocioException("O desconto não pode ser maior que o subtotal.");

                var cliente = _cmbCliente.SelectedItem as Cliente;
                var venda = new Venda
                {
                    IdCliente = cliente?.IdCliente > 0 ? cliente.IdCliente : null,
                    IdUsuario = Sessao.IdUsuario,
                    FormaPagamento = _cmbPagamento.SelectedItem.ToString(),
                    Desconto = desconto,
                    Itens = _carrinho.ToList()
                };
                venda.CalcularTotais();

                if (!Mensagem.Confirmar($"Confirmar a venda?\n\nCliente: {cliente?.Nome}\nItens: {venda.Itens.Count}\nTotal: {venda.ValorTotal:C2}"))
                    return;

                int id = _vendaDao.Registrar(venda);
                Mensagem.Info($"Venda #{id} registrada com sucesso!\nTotal: {venda.ValorTotal:C2}\n\nO estoque foi atualizado automaticamente.");
                LimparVenda();
                CarregarProdutos();
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }

        private void LimparVenda()
        {
            _carrinho.Clear();
            _txtDesconto.Text = "0,00";
            if (_cmbCliente.Items.Count > 0) _cmbCliente.SelectedIndex = 0;
            _cmbPagamento.SelectedIndex = 0;
        }
    }
}
