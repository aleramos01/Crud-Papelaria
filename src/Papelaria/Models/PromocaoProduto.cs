namespace Papelaria.Models
{
    /// <summary>Tabela associativa N:N entre Promoção e Produto.</summary>
    public class PromocaoProduto
    {
        public int IdPromocao { get; set; }
        public int IdProduto { get; set; }
        public string Produto { get; set; }
        public decimal PrecoVenda { get; set; }
        public decimal PercentualDesconto { get; set; }
        public decimal PrecoPromocional => Math.Round(PrecoVenda * (1 - PercentualDesconto / 100m), 2);
    }
}
