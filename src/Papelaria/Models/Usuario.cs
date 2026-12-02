namespace Papelaria.Models
{
    /// <summary>Perfis de acesso usados no controle de permissões.</summary>
    public enum PerfilUsuario { ADMIN, VENDEDOR, ESTOQUISTA }

    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string Nome { get; set; }
        public string Login { get; set; }
        public string SenhaHash { get; set; }
        public PerfilUsuario Perfil { get; set; } = PerfilUsuario.VENDEDOR;
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }
    }
}
