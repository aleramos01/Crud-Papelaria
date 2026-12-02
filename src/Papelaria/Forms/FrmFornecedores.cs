using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    public class FrmFornecedores : FrmCadastroBase
    {
        private readonly FornecedorDAO _dao = new();
        private readonly TextBox _txtRazao = new() { MaxLength = 150 };
        private readonly TextBox _txtFantasia = new() { MaxLength = 150 };
        private readonly TextBox _txtCnpj = new() { MaxLength = 18 };
        private readonly TextBox _txtTelefone = new() { MaxLength = 20 };
        private readonly TextBox _txtEmail = new() { MaxLength = 120 };
        private readonly TextBox _txtContato = new() { MaxLength = 100 };
        private readonly CheckBox _chkAtivo = new() { Text = "Ativo", Checked = true };

        public FrmFornecedores()
        {
            MontarLayout("Cadastro de Fornecedores");
            AdicionarCampo("Razão social *", _txtRazao, 320);
            AdicionarCampo("Nome fantasia", _txtFantasia, 240);
            AdicionarCampo("CNPJ *", _txtCnpj, 170);
            AdicionarCampo("Telefone", _txtTelefone, 150);
            AdicionarCampo("E-mail", _txtEmail, 260);
            AdicionarCampo("Contato", _txtContato, 200);
            AdicionarCampo(" ", _chkAtivo, 80);
            TxtPesquisa.PlaceholderText = "razão social, fantasia ou CNPJ";
            Tema.DefinirColunas(Grid, "IdFornecedor", "RazaoSocial", "NomeFantasia", "Cnpj", "Telefone", "Email", "Contato", "Ativo");
        }

        protected override void CarregarDados(string filtro) => Grid.DataSource = _dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var f = (Fornecedor)item;
            EditarRegistro(f.IdFornecedor);
            _txtRazao.Text = f.RazaoSocial;
            _txtFantasia.Text = f.NomeFantasia;
            _txtCnpj.Text = f.Cnpj;
            _txtTelefone.Text = f.Telefone;
            _txtEmail.Text = f.Email;
            _txtContato.Text = f.Contato;
            _chkAtivo.Checked = f.Ativo;
        }

        protected override void LimparCampos()
        {
            foreach (var t in new[] { _txtRazao, _txtFantasia, _txtCnpj, _txtTelefone, _txtEmail, _txtContato }) t.Clear();
            _chkAtivo.Checked = true;
            _txtRazao.Focus();
        }

        protected override void Salvar()
        {
            Validador.Obrigatorio(_txtRazao.Text, "Razão social");
            Validador.Obrigatorio(_txtCnpj.Text, "CNPJ");
            if (System.Text.RegularExpressions.Regex.Replace(_txtCnpj.Text, @"\D", "").Length != 14)
                throw new RegraNegocioException("CNPJ deve conter 14 dígitos.");
            Validador.Email(_txtEmail.Text);

            var f = new Fornecedor
            {
                IdFornecedor = IdAtual,
                RazaoSocial = _txtRazao.Text.Trim(),
                NomeFantasia = Validador.NuloSeVazio(_txtFantasia.Text),
                Cnpj = _txtCnpj.Text.Trim(),
                Telefone = Validador.NuloSeVazio(_txtTelefone.Text),
                Email = Validador.NuloSeVazio(_txtEmail.Text),
                Contato = Validador.NuloSeVazio(_txtContato.Text),
                Ativo = _chkAtivo.Checked
            };
            if (IdAtual == 0) _dao.Inserir(f); else _dao.Atualizar(f);
        }

        protected override void Excluir(int id) => _dao.Excluir(id);
    }
}
