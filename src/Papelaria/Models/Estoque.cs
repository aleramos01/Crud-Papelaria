namespace Papelaria.Models
{
    /// <summary>Saldo atual de um produto (relação 1:1 com Produto).</summary>
    public class Estoque
    {
        public int IdProduto { get; set; }
        public int Quantidade { get; set; }
        public int EstoqueMinimo { get; set; }
        public string Localizacao { get; set; }
        public DateTime AtualizadoEm { get; set; }
    }
}
