namespace Papelaria.Models
{
    public class ItemVenda
    {
        public int IdItemVenda { get; set; }
        public int IdVenda { get; set; }
        public int IdProduto { get; set; }
        public string Produto { get; set; }
        public int Quantidade { get; set; }
        /// <summary>Preço de tabela do produto no momento da venda.</summary>
        public decimal PrecoTabela { get; set; }
        /// <summary>Preço efetivamente cobrado (com promoção).</summary>
        public decimal PrecoUnitario { get; set; }
        public decimal DescontoItem => Math.Round((PrecoTabela - PrecoUnitario) * Quantidade, 2);
        public decimal Subtotal => Math.Round(PrecoUnitario * Quantidade, 2);
    }
}
