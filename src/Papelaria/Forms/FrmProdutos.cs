using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    public class FrmProdutos : FrmCadastroBase
    {
        private readonly ProdutoDAO _dao = new();
        private readonly CategoriaDAO _categoriaDao = new();

        // filtros
        private readonly ComboBox _cmbFiltroCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(6, 6, 6, 0) };
        private readonly CheckBox _chkEstoqueBaixo = new() { Text = "Somente estoque baixo", AutoSize = true, Margin = new Padding(10, 9, 0, 0) };

        // campos
        private readonly TextBox _txtCodigo = new() { MaxLength = 20 };
        private readonly TextBox _txtNome = new() { MaxLength = 120 };
        private readonly TextBox _txtDescricao = new() { MaxLength = 255 };
        private readonly ComboBox _cmbCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _txtCusto = new() { TextAlign = HorizontalAlignment.Right };
        private readonly TextBox _txtVenda = new() { TextAlign = HorizontalAlignment.Right };
        private readonly TextBox _txtUnidade = new() { MaxLength = 5, Text = "UN" };
        private readonly NumericUpDown _numMinimo = new() { Maximum = 100000, Value = 5 };
        private readonly TextBox _txtLocal = new() { MaxLength = 50 };
        private readonly NumericUpDown _numInicial = new() { Maximum = 100000 };
        private readonly CheckBox _chkAtivo = new() { Text = "Ativo", Checked = true };
        private Button _btnFornecedores;

        public FrmProdutos()
        {
            MontarLayout("Cadastro de Produtos", 200);

            PainelPesquisa.Controls.Add(Tema.Rotulo("Categoria:"));
            PainelPesquisa.Controls.Add(_cmbFiltroCategoria);
            PainelPesquisa.Controls.Add(_chkEstoqueBaixo);
            _cmbFiltroCategoria.SelectedIndexChanged += (s, e) => Carregar();
            _chkEstoqueBaixo.CheckedChanged += (s, e) => Carregar();
            TxtPesquisa.PlaceholderText = "nome, código de barras ou descrição";

            AdicionarCampo("Código de barras", _txtCodigo, 150);
            AdicionarCampo("Nome *", _txtNome, 280);
            AdicionarCampo("Descrição", _txtDescricao, 300);
            AdicionarCampo("Categoria *", _cmbCategoria, 200);
            AdicionarCampo("Preço de custo *", _txtCusto, 120);
            AdicionarCampo("Preço de venda *", _txtVenda, 120);
            AdicionarCampo("Unidade", _txtUnidade, 70);
            AdicionarCampo("Estoque mínimo", _numMinimo, 110);
            AdicionarCampo("Localização", _txtLocal, 110);
            AdicionarCampo("Qtd. inicial", _numInicial, 100);
            AdicionarCampo(" ", _chkAtivo, 80);

            _btnFornecedores = Tema.Botao("Fornecedores do produto", Tema.PrimariaEscura, 200);
            _btnFornecedores.Click += (s, e) => AbrirFornecedores();
            PainelBotoes.Controls.Add(_btnFornecedores);
            PainelBotoes.Controls.SetChildIndex(_btnFornecedores, 3);

            Tema.DefinirColunas(Grid, "IdProduto", "CodigoBarras", "Nome", "Categoria", "PrecoCusto",
                                "PrecoVenda", "DescontoPromocao", "PrecoFinal", "Quantidade", "EstoqueMinimo", "Unidade", "Ativo");

            // destaca em vermelho os produtos com estoque baixo
            Grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && Grid.Rows[e.RowIndex].DataBoundItem is Produto p && p.EstoqueBaixo)
                    e.CellStyle.ForeColor = Tema.Perigo;
            };
        }

        protected override void CarregarAuxiliares()
        {
            var categorias = _categoriaDao.Listar();
            _cmbCategoria.DataSource = categorias;
            _cmbCategoria.DisplayMember = "Nome";
            _cmbCategoria.ValueMember = "IdCategoria";

            var filtro = new List<Categoria> { new() { IdCategoria = 0, Nome = "(Todas)" } };
            filtro.AddRange(categorias);
            _cmbFiltroCategoria.DataSource = filtro;
            _cmbFiltroCategoria.DisplayMember = "Nome";
            _cmbFiltroCategoria.ValueMember = "IdCategoria";
        }

        /// <summary>Permite abrir a tela já filtrando estoque baixo (atalho do dashboard).</summary>
        public FrmProdutos SomenteEstoqueBaixo()
        {
            _chkEstoqueBaixo.Checked = true;
            return this;
        }

        protected override void CarregarDados(string filtro)
        {
            int? cat = _cmbFiltroCategoria.SelectedValue is int id && id > 0 ? id : null;
            Grid.DataSource = _dao.Listar(filtro, cat, _chkEstoqueBaixo.Checked);
        }

        protected override void PreencherCampos(object item)
        {
            var p = (Produto)item;
            EditarRegistro(p.IdProduto);
            _txtCodigo.Text = p.CodigoBarras;
            _txtNome.Text = p.Nome;
            _txtDescricao.Text = p.Descricao;
            _cmbCategoria.SelectedValue = p.IdCategoria;
            _txtCusto.Text = Validador.Texto(p.PrecoCusto);
            _txtVenda.Text = Validador.Texto(p.PrecoVenda);
            _txtUnidade.Text = p.Unidade;
            _numMinimo.Value = p.EstoqueMinimo;
            _txtLocal.Text = p.Localizacao;
            _numInicial.Value = 0;
            _numInicial.Enabled = false; // saldo só muda via movimentação de estoque
            _chkAtivo.Checked = p.Ativo;
            _btnFornecedores.Enabled = true;
        }

        protected override void LimparCampos()
        {
            foreach (var t in new[] { _txtCodigo, _txtNome, _txtDescricao, _txtCusto, _txtVenda, _txtLocal }) t.Clear();
            _txtUnidade.Text = "UN";
            _numMinimo.Value = 5;
            _numInicial.Value = 0;
            _numInicial.Enabled = true;
            _chkAtivo.Checked = true;
            if (_cmbCategoria.Items.Count > 0) _cmbCategoria.SelectedIndex = 0;
            if (_btnFornecedores != null) _btnFornecedores.Enabled = false;
            _txtNome.Focus();
        }

        protected override void Salvar()
        {
            Validador.Obrigatorio(_txtNome.Text, "Nome");
            if (_cmbCategoria.SelectedValue == null) throw new RegraNegocioException("Selecione a categoria.");
            decimal custo = Validador.Decimal(_txtCusto.Text, "Preço de custo");
            decimal venda = Validador.Decimal(_txtVenda.Text, "Preço de venda", permiteZero: false);
            if (venda < custo && !Mensagem.Confirmar("O preço de venda está abaixo do custo. Deseja continuar?"))
                return;

            var p = new Produto
            {
                IdProduto = IdAtual,
                CodigoBarras = Validador.NuloSeVazio(_txtCodigo.Text),
                Nome = _txtNome.Text.Trim(),
                Descricao = Validador.NuloSeVazio(_txtDescricao.Text),
                IdCategoria = (int)_cmbCategoria.SelectedValue,
                PrecoCusto = custo,
                PrecoVenda = venda,
                Unidade = _txtUnidade.Text,
                EstoqueMinimo = (int)_numMinimo.Value,
                Localizacao = Validador.NuloSeVazio(_txtLocal.Text),
                Ativo = _chkAtivo.Checked
            };
            if (IdAtual == 0) _dao.Inserir(p, (int)_numInicial.Value, Sessao.IdUsuario);
            else _dao.Atualizar(p);
        }

        protected override void Excluir(int id) => _dao.Excluir(id);

        private void AbrirFornecedores()
        {
            if (IdAtual == 0) return;
            using var frm = new FrmProdutoFornecedores(IdAtual, _txtNome.Text);
            frm.ShowDialog(this);
        }
    }
}
