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

        // Campos vindos de JOIN (somente leitura na tela)
        public string Categoria { get; set; }
        public int Quantidade { get; set; }
        public int EstoqueMinimo { get; set; }
        public string Localizacao { get; set; }

        /// <summary>Percentual de desconto da melhor promoção vigente (0 se não houver).</summary>
        public decimal DescontoPromocao { get; set; }

        /// <summary>Preço final considerando a promoção vigente.</summary>
        public decimal PrecoFinal => Math.Round(PrecoVenda * (1 - DescontoPromocao / 100m), 2);

        public bool EstoqueBaixo => Quantidade <= EstoqueMinimo;

        public override string ToString() => Nome;
    }
}
