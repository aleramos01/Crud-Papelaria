using Papelaria.DAO;
using Papelaria.Database;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    public class FrmLogin : Form
    {
        private readonly TextBox _txtLogin = new() { Width = 280, Font = new Font("Segoe UI", 11f) };
        private readonly TextBox _txtSenha = new() { Width = 280, Font = new Font("Segoe UI", 11f), UseSystemPasswordChar = true };
        private int _tentativas;

        public FrmLogin()
        {
            Text = "Papelaria - Login";
            Size = new Size(420, 430);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Tema.Aplicar(this);

            var topo = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Tema.PrimariaEscura };
            topo.Controls.Add(new Label
            {
                Text = "Papelaria\nSistema de Gestão",
                ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 15f),
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter
            });

            var corpo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(55, 20, 0, 0) };
            var btnEntrar = Tema.Botao("Entrar", Tema.Primaria, 280);
            btnEntrar.Height = 40;
            corpo.Controls.Add(new Label { Text = "Usuário", AutoSize = true, Margin = new Padding(0, 6, 0, 2) });
            corpo.Controls.Add(_txtLogin);
            corpo.Controls.Add(new Label { Text = "Senha", AutoSize = true, Margin = new Padding(0, 10, 0, 2) });
            corpo.Controls.Add(_txtSenha);
            btnEntrar.Margin = new Padding(0, 20, 0, 0);
            corpo.Controls.Add(btnEntrar);
            corpo.Controls.Add(new Label { Text = "Teste: admin / admin123", AutoSize = true, ForeColor = Tema.Neutro, Margin = new Padding(0, 12, 0, 0) });

            Controls.Add(corpo);
            Controls.Add(topo);

            AcceptButton = btnEntrar;
            btnEntrar.Click += (s, e) => Entrar();
            Shown += (s, e) => _txtLogin.Focus();
        }

        private void Entrar()
        {
            try
            {
                Validador.Obrigatorio(_txtLogin.Text, "Usuário");
                Validador.Obrigatorio(_txtSenha.Text, "Senha");

                if (!Conexao.TestarConexao(out var erro))
                {
                    Mensagem.Aviso("Não foi possível conectar ao banco de dados MySQL.\n" +
                                   "Verifique se o serviço está ativo e a string de conexão no arquivo Papelaria.dll.config.\n\n" + erro);
                    return;
                }

                var usuario = new UsuarioDAO().Autenticar(_txtLogin.Text, _txtSenha.Text);
                if (usuario == null)
                {
                    _tentativas++;
                    AuditoriaDAO.Registrar("LOGIN_FALHA", "usuarios", null, $"Login: {_txtLogin.Text.Trim()}");
                    if (_tentativas >= 5)
                    {
                        Mensagem.Aviso("Número máximo de tentativas excedido. O sistema será encerrado.");
                        DialogResult = DialogResult.Cancel;
                        return;
                    }
                    Mensagem.Aviso("Usuário ou senha inválidos, ou usuário inativo.");
                    _txtSenha.Clear();
                    _txtSenha.Focus();
                    return;
                }

                Sessao.UsuarioLogado = usuario;
                AuditoriaDAO.Registrar("LOGIN", "usuarios", usuario.IdUsuario, null);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { Mensagem.Erro(ex); }
        }
    }
}
