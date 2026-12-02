namespace Papelaria.Models
{
    /// <summary>Tabela associativa N:N entre Produto e Fornecedor.</summary>
    public class ProdutoFornecedor
    {
        public int IdProduto { get; set; }
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; }
        public decimal PrecoCompra { get; set; }
        public int? PrazoEntrega { get; set; }
    }
}
