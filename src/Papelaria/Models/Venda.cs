namespace Papelaria.Models
{
    public class Venda
    {
        public int IdVenda { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; }
        public int IdUsuario { get; set; }
        public string Vendedor { get; set; }
        public DateTime DataVenda { get; set; }
        public string FormaPagamento { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Desconto { get; set; }
        public decimal ValorTotal { get; set; }
        public string Status { get; set; } = "CONCLUIDA";

        public List<ItemVenda> Itens { get; set; } = new();

        /// <summary>Recalcula subtotal e total a partir dos itens (cálculo automático).</summary>
        public void CalcularTotais()
        {
            Subtotal = Itens.Sum(i => i.Subtotal);
            if (Desconto > Subtotal) Desconto = Subtotal;
            ValorTotal = Subtotal - Desconto;
        }
    }
}
