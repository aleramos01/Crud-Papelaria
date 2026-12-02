using System.Globalization;
using Papelaria.Forms;
using Papelaria.Utils;

namespace Papelaria
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            var br = new CultureInfo("pt-BR");
            CultureInfo.DefaultThreadCurrentCulture = br;
            CultureInfo.DefaultThreadCurrentUICulture = br;
            Thread.CurrentThread.CurrentCulture = br;
            Thread.CurrentThread.CurrentUICulture = br;

            ApplicationConfiguration.Initialize();

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Mensagem.Erro(e.Exception);

            while (true)
            {
                using (var login = new FrmLogin())
                    if (login.ShowDialog() != DialogResult.OK) return;

                using var principal = new FrmPrincipal();
                Application.Run(principal);
                if (!principal.TrocarUsuario) return;
                Sessao.UsuarioLogado = null;
            }
        }
    }
}
