using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    /// <summary>Cadastro de promoções e seus produtos participantes (N:N Promoção-Produto).</summary>
    public class FrmPromocoes : FrmCadastroBase
    {
        private readonly PromocaoDAO _dao = new();
        private readonly ProdutoDAO _produtoDao = new();
        private readonly BindingList<PromocaoProduto> _produtos = new();

        private readonly TextBox _txtNome = new() { MaxLength = 100 };
        private readonly TextBox _txtDescricao = new() { MaxLength = 255 };
        private readonly DateTimePicker _dtInicio = new() { Format = DateTimePickerFormat.Short };
        private readonly DateTimePicker _dtFim = new() { Format = DateTimePickerFormat.Short };
        private readonly CheckBox _chkAtiva = new() { Text = "Ativa", Checked = true };
        private readonly ComboBox _cmbProduto = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numPerc = new() { Minimum = 1, Maximum = 90, Value = 10, DecimalPlaces = 2 };
        private readonly DataGridView _gridProdutos = Tema.Grid();

        public FrmPromocoes()
        {
            MontarLayout("Promoções", 300);
            AdicionarCampo("Nome *", _txtNome, 260);
            AdicionarCampo("Descrição", _txtDescricao, 320);
            AdicionarCampo("Início *", _dtInicio, 120);
            AdicionarCampo("Fim *", _dtFim, 120);
            AdicionarCampo(" ", _chkAtiva, 70);

            // sub-área: produtos participantes
            var linhaProduto = new FlowLayoutPanel { Width = 1020, Height = 40, WrapContents = false };
            var btnAdd = Tema.Botao("Incluir produto", Tema.Primaria, 140);
            var btnRem = Tema.Botao("Remover", Tema.Perigo, 100);
            _cmbProduto.Width = 320;
            _numPerc.Width = 80;
            linhaProduto.Controls.AddRange(new Control[] { Tema.Rotulo("Produto:"), _cmbProduto, Tema.Rotulo("Desconto %:"), _numPerc, btnAdd, btnRem });
            PainelCampos.Controls.Add(linhaProduto);

            _gridProdutos.Dock = DockStyle.None;
            _gridProdutos.Size = new Size(1020, 120);
            _gridProdutos.DataSource = _produtos;
            Tema.DefinirColunas(_gridProdutos, "Produto", "PrecoVenda", "PercentualDesconto", "PrecoPromocional");
            PainelCampos.Controls.Add(_gridProdutos);

            btnAdd.Click += (s, e) => IncluirProduto();
            btnRem.Click += (s, e) => { if (_gridProdutos.CurrentRow?.DataBoundItem is PromocaoProduto pp) _produtos.Remove(pp); };

            Tema.DefinirColunas(Grid, "IdPromocao", "Nome", "Descricao", "DataInicio", "DataFim", "Ativa", "Vigente");
        }

        protected override void CarregarAuxiliares()
        {
            _cmbProduto.DataSource = _produtoDao.Listar(somenteAtivos: true);
            _cmbProduto.DisplayMember = "Nome";
        }

        protected override void CarregarDados(string filtro) => Grid.DataSource = _dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var p = (Promocao)item;
            EditarRegistro(p.IdPromocao);
            _txtNome.Text = p.Nome;
            _txtDescricao.Text = p.Descricao;
            _dtInicio.Value = p.DataInicio;
            _dtFim.Value = p.DataFim;
            _chkAtiva.Checked = p.Ativa;
            _produtos.Clear();
            foreach (var pp in _dao.ListarProdutos(p.IdPromocao)) _produtos.Add(pp);
        }

        protected override void LimparCampos()
        {
            _txtNome.Clear();
            _txtDescricao.Clear();
            _dtInicio.Value = DateTime.Today;
            _dtFim.Value = DateTime.Today.AddDays(7);
            _chkAtiva.Checked = true;
            _produtos.Clear();
        }

        private void IncluirProduto()
        {
            if (_cmbProduto.SelectedItem is not Produto p) return;
            var existente = _produtos.FirstOrDefault(x => x.IdProduto == p.IdProduto);
            if (existente != null) _produtos.Remove(existente);
            _produtos.Add(new PromocaoProduto
            {
                IdProduto = p.IdProduto,
                Produto = p.Nome,
                PrecoVenda = p.PrecoVenda,
                PercentualDesconto = _numPerc.Value
            });
        }

        protected override void Salvar()
        {
            Validador.Obrigatorio(_txtNome.Text, "Nome");
            if (_dtFim.Value.Date < _dtInicio.Value.Date)
                throw new RegraNegocioException("A data final deve ser igual ou posterior à data inicial.");
            if (_produtos.Count == 0)
                throw new RegraNegocioException("Inclua pelo menos um produto na promoção.");

            _dao.Salvar(new Promocao
            {
                IdPromocao = IdAtual,
                Nome = _txtNome.Text.Trim(),
                Descricao = Validador.NuloSeVazio(_txtDescricao.Text),
                DataInicio = _dtInicio.Value.Date,
                DataFim = _dtFim.Value.Date,
                Ativa = _chkAtiva.Checked,
                Produtos = _produtos.ToList()
            });
        }

        protected override void Excluir(int id) => _dao.Excluir(id);
    }
}
