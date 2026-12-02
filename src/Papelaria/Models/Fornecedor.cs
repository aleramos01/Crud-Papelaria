namespace Papelaria.Models
{
    public class Fornecedor
    {
        public int IdFornecedor { get; set; }
        public string RazaoSocial { get; set; }
        public string NomeFantasia { get; set; }
        public string Cnpj { get; set; }
        public string Telefone { get; set; }
        public string Email { get; set; }
        public string Contato { get; set; }
        public bool Ativo { get; set; } = true;

        public override string ToString() => string.IsNullOrWhiteSpace(NomeFantasia) ? RazaoSocial : NomeFantasia;
    }
}
