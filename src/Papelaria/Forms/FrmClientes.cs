using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    public class FrmClientes : FrmCadastroBase
    {
        private static readonly string[] Ufs =
        {
            "", "AC","AL","AP","AM","BA","CE","DF","ES","GO","MA","MT","MS","MG","PA",
            "PB","PR","PE","PI","RJ","RN","RS","RO","RR","SC","SP","SE","TO"
        };

        private readonly ClienteDAO _dao = new();
        private readonly TextBox _txtNome = new() { MaxLength = 120 };
        private readonly TextBox _txtDoc = new() { MaxLength = 18 };
        private readonly TextBox _txtTelefone = new() { MaxLength = 20 };
        private readonly TextBox _txtEmail = new() { MaxLength = 120 };
        private readonly TextBox _txtEndereco = new() { MaxLength = 200 };
        private readonly TextBox _txtCidade = new() { MaxLength = 80 };
        private readonly ComboBox _cmbUf = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox _chkAtivo = new() { Text = "Ativo", Checked = true };

        public FrmClientes()
        {
            MontarLayout("Cadastro de Clientes");
            _cmbUf.Items.AddRange(Ufs);
            AdicionarCampo("Nome *", _txtNome, 320);
            AdicionarCampo("CPF / CNPJ", _txtDoc, 170);
            AdicionarCampo("Telefone", _txtTelefone, 150);
            AdicionarCampo("E-mail", _txtEmail, 260);
            AdicionarCampo("Endereço", _txtEndereco, 320);
            AdicionarCampo("Cidade", _txtCidade, 200);
            AdicionarCampo("UF", _cmbUf, 70);
            AdicionarCampo(" ", _chkAtivo, 80);
            TxtPesquisa.PlaceholderText = "nome, CPF/CNPJ, e-mail ou cidade";
            Tema.DefinirColunas(Grid, "IdCliente", "Nome", "CpfCnpj", "Telefone", "Email", "Cidade", "Uf", "Ativo");
        }

        protected override void CarregarDados(string filtro) => Grid.DataSource = _dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var c = (Cliente)item;
            EditarRegistro(c.IdCliente);
            _txtNome.Text = c.Nome;
            _txtDoc.Text = c.CpfCnpj;
            _txtTelefone.Text = c.Telefone;
            _txtEmail.Text = c.Email;
            _txtEndereco.Text = c.Endereco;
            _txtCidade.Text = c.Cidade;
            _cmbUf.SelectedItem = c.Uf ?? "";
            _chkAtivo.Checked = c.Ativo;
        }

        protected override void LimparCampos()
        {
            foreach (var t in new[] { _txtNome, _txtDoc, _txtTelefone, _txtEmail, _txtEndereco, _txtCidade }) t.Clear();
            _cmbUf.SelectedIndex = 0;
            _chkAtivo.Checked = true;
            _txtNome.Focus();
        }

        protected override void Salvar()
        {
            Validador.Obrigatorio(_txtNome.Text, "Nome");
            Validador.CpfCnpj(_txtDoc.Text);
            Validador.Email(_txtEmail.Text);

            var c = new Cliente
            {
                IdCliente = IdAtual,
                Nome = _txtNome.Text.Trim(),
                CpfCnpj = Validador.NuloSeVazio(_txtDoc.Text),
                Telefone = Validador.NuloSeVazio(_txtTelefone.Text),
                Email = Validador.NuloSeVazio(_txtEmail.Text),
                Endereco = Validador.NuloSeVazio(_txtEndereco.Text),
                Cidade = Validador.NuloSeVazio(_txtCidade.Text),
                Uf = Validador.NuloSeVazio(_cmbUf.SelectedItem?.ToString()),
                Ativo = _chkAtivo.Checked
            };
            if (IdAtual == 0) _dao.Inserir(c); else _dao.Atualizar(c);
        }

        protected override void Excluir(int id) => _dao.Excluir(id);
    }
}
