namespace Papelaria.Models
{
    public class Categoria
    {
        public int IdCategoria { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; }

        public override string ToString() => Nome;
    }
}
