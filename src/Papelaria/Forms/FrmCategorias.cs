using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.Forms
{
    public class FrmCategorias : FrmCadastroBase
    {
        private readonly CategoriaDAO _dao = new();
        private readonly TextBox _txtNome = new() { MaxLength = 60 };
        private readonly TextBox _txtDescricao = new() { MaxLength = 200 };

        public FrmCategorias()
        {
            MontarLayout("Cadastro de Categorias", 120);
            AdicionarCampo("Nome *", _txtNome, 260);
            AdicionarCampo("Descrição", _txtDescricao, 500);
            Tema.DefinirColunas(Grid, "IdCategoria", "Nome", "Descricao");
        }

        protected override void CarregarDados(string filtro) => Grid.DataSource = _dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var c = (Categoria)item;
            EditarRegistro(c.IdCategoria);
            _txtNome.Text = c.Nome;
            _txtDescricao.Text = c.Descricao;
        }

        protected override void LimparCampos()
        {
            _txtNome.Clear();
            _txtDescricao.Clear();
            _txtNome.Focus();
        }

        protected override void Salvar()
        {
            Validador.Obrigatorio(_txtNome.Text, "Nome");
            var c = new Categoria
            {
                IdCategoria = IdAtual,
                Nome = _txtNome.Text.Trim(),
                Descricao = Validador.NuloSeVazio(_txtDescricao.Text)
            };
            if (IdAtual == 0) _dao.Inserir(c); else _dao.Atualizar(c);
        }

        protected override void Excluir(int id) => _dao.Excluir(id);
    }
}
