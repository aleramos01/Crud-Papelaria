namespace Papelaria.Models
{
    public enum TipoMovimentacao { ENTRADA, SAIDA }

    public class MovimentacaoEstoque
    {
        public int IdMovimentacao { get; set; }
        public int IdProduto { get; set; }
        public string Produto { get; set; }
        public int IdUsuario { get; set; }
        public string Usuario { get; set; }
        public TipoMovimentacao Tipo { get; set; }
        public int Quantidade { get; set; }
        public string Motivo { get; set; }
        public int? IdVenda { get; set; }
        public int? IdPedido { get; set; }
        public DateTime DataMovimentacao { get; set; }
    }
}
