namespace Papelaria.Models
{
    public class Promocao
    {
        public int IdPromocao { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; }
        public DateTime DataInicio { get; set; } = DateTime.Today;
        public DateTime DataFim { get; set; } = DateTime.Today.AddDays(7);
        public bool Ativa { get; set; } = true;

        public bool Vigente => Ativa && DateTime.Today >= DataInicio.Date && DateTime.Today <= DataFim.Date;

        public List<PromocaoProduto> Produtos { get; set; } = new();
    }
}
