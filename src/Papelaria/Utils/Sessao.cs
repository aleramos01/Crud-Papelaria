using Papelaria.Models;

namespace Papelaria.Utils
{
    public static class Sessao
    {
        public static Usuario UsuarioLogado { get; set; }

        public static int IdUsuario => UsuarioLogado?.IdUsuario ?? 0;

        public static bool EhAdmin => UsuarioLogado?.Perfil == PerfilUsuario.ADMIN;

        public static bool PodeVender =>
            UsuarioLogado != null && UsuarioLogado.Perfil != PerfilUsuario.ESTOQUISTA;

        public static bool PodeGerenciarEstoque =>
            UsuarioLogado != null && UsuarioLogado.Perfil != PerfilUsuario.VENDEDOR;
    }
}
