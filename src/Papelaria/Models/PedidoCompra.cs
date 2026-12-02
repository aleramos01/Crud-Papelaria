namespace Papelaria.Models
{
    public class PedidoCompra
    {
        public int IdPedido { get; set; }
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; }
        public int IdUsuario { get; set; }
        public string Usuario { get; set; }
        public DateTime DataPedido { get; set; }
        public DateTime? DataRecebimento { get; set; }
        public string Status { get; set; } = "ABERTO";
        public decimal ValorTotal { get; set; }
        public string Observacao { get; set; }

        public List<ItemPedidoCompra> Itens { get; set; } = new();
    }
}
