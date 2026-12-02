using Papelaria.Models;

namespace Papelaria.Utils
{
    /// <summary>Guarda o usuário autenticado durante a execução do sistema.</summary>
    public static class Sessao
    {
        public static Usuario UsuarioLogado { get; set; }

        public static int IdUsuario => UsuarioLogado?.IdUsuario ?? 0;

        public static bool EhAdmin => UsuarioLogado?.Perfil == PerfilUsuario.ADMIN;

        /// <summary>Controle de permissões por perfil.</summary>
        public static bool PodeVender =>
            UsuarioLogado != null && UsuarioLogado.Perfil != PerfilUsuario.ESTOQUISTA;

        public static bool PodeGerenciarEstoque =>
            UsuarioLogado != null && UsuarioLogado.Perfil != PerfilUsuario.VENDEDOR;
    }
}
