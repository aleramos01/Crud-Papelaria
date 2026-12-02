namespace Papelaria.Models
{
    public class Produto
    {
        public int IdProduto { get; set; }
        public string CodigoBarras { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; }
        public int IdCategoria { get; set; }
        public decimal PrecoCusto { get; set; }
        public decimal PrecoVenda { get; set; }
        public string Unidade { get; set; } = "UN";
        public bool Ativo { get; set; } = true;

        public string Categoria { get; set; }
        public int Quantidade { get; set; }
        public int EstoqueMinimo { get; set; }
        public string Localizacao { get; set; }

        public decimal DescontoPromocao { get; set; }

        public decimal PrecoFinal => Math.Round(PrecoVenda * (1 - DescontoPromocao / 100m), 2);

        public bool EstoqueBaixo => Quantidade <= EstoqueMinimo;

        public override string ToString() => Nome;
    }
}
