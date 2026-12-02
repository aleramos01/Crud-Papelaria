using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    public class FrmUsuarios : FrmCadastroBase
    {
        private readonly UsuarioDAO _dao = new();
        private readonly TextBox _txtNome = new() { MaxLength = 100 };
        private readonly TextBox _txtLogin = new() { MaxLength = 50 };
        private readonly TextBox _txtSenha = new() { UseSystemPasswordChar = true, MaxLength = 50 };
        private readonly TextBox _txtConfirma = new() { UseSystemPasswordChar = true, MaxLength = 50 };
        private readonly ComboBox _cmbPerfil = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox _chkAtivo = new() { Text = "Ativo", Checked = true };
        private readonly Label _lblDica = new()
        {
            Text = "Na alteração, deixe a senha em branco para mantê-la.",
            AutoSize = true, ForeColor = Tema.Neutro, Margin = new Padding(8, 20, 0, 0)
        };

        public FrmUsuarios()
        {
            MontarLayout("Cadastro de Usuários", 150);
            _cmbPerfil.DataSource = Enum.GetValues(typeof(PerfilUsuario));
            AdicionarCampo("Nome *", _txtNome, 260);
            AdicionarCampo("Login *", _txtLogin, 160);
            AdicionarCampo("Senha *", _txtSenha, 150);
            AdicionarCampo("Confirmar senha *", _txtConfirma, 150);
            AdicionarCampo("Perfil *", _cmbPerfil, 140);
            AdicionarCampo(" ", _chkAtivo, 80);
            PainelCampos.Controls.Add(_lblDica);
            Tema.DefinirColunas(Grid, "IdUsuario", "Nome", "Login", "Perfil", "Ativo", "CriadoEm");
        }

        protected override void CarregarDados(string filtro) => Grid.DataSource = _dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var u = (Usuario)item;
            EditarRegistro(u.IdUsuario);
            _txtNome.Text = u.Nome;
            _txtLogin.Text = u.Login;
            _txtSenha.Clear();
            _txtConfirma.Clear();
            _cmbPerfil.SelectedItem = u.Perfil;
            _chkAtivo.Checked = u.Ativo;
        }

        protected override void LimparCampos()
        {
            _txtNome.Clear(); _txtLogin.Clear(); _txtSenha.Clear(); _txtConfirma.Clear();
            _cmbPerfil.SelectedItem = PerfilUsuario.VENDEDOR;
            _chkAtivo.Checked = true;
            _txtNome.Focus();
        }

        protected override void Salvar()
        {
            Validador.Obrigatorio(_txtNome.Text, "Nome");
            Validador.Obrigatorio(_txtLogin.Text, "Login");
            if (IdAtual == 0) Validador.Obrigatorio(_txtSenha.Text, "Senha");
            if (_txtSenha.Text.Length > 0 && _txtSenha.Text.Length < 6)
                throw new RegraNegocioException("A senha deve ter pelo menos 6 caracteres.");
            if (_txtSenha.Text != _txtConfirma.Text)
                throw new RegraNegocioException("A confirmação de senha não confere.");

            var u = new Usuario
            {
                IdUsuario = IdAtual,
                Nome = _txtNome.Text.Trim(),
                Login = _txtLogin.Text.Trim(),
                Perfil = (PerfilUsuario)_cmbPerfil.SelectedItem,
                Ativo = _chkAtivo.Checked
            };
            if (IdAtual == Sessao.IdUsuario && (!u.Ativo || u.Perfil != PerfilUsuario.ADMIN))
                throw new RegraNegocioException("Você não pode desativar nem rebaixar o seu próprio usuário.");

            if (IdAtual == 0) _dao.Inserir(u, _txtSenha.Text);
            else _dao.Atualizar(u, _txtSenha.Text);
        }

        protected override void Excluir(int id) => _dao.Excluir(id);
    }
}
