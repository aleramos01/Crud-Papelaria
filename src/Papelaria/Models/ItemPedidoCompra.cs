namespace Papelaria.Models
{
    public class ItemPedidoCompra
    {
        public int IdItemPedido { get; set; }
        public int IdPedido { get; set; }
        public int IdProduto { get; set; }
        public string Produto { get; set; }
        public int Quantidade { get; set; }
        public decimal CustoUnitario { get; set; }
        public decimal Subtotal => Math.Round(CustoUnitario * Quantidade, 2);
    }
}
