using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class CategoriaDAO
    {
        public List<Categoria> Listar(string filtro = "")
        {
            const string sql = "SELECT * FROM categorias WHERE nome LIKE @f ORDER BY nome";
            var lista = new List<Categoria>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@f", $"%{filtro}%");
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new Categoria
                {
                    IdCategoria = DbHelper.Int(r, "id_categoria"),
                    Nome = DbHelper.Str(r, "nome"),
                    Descricao = DbHelper.Str(r, "descricao")
                });
            return lista;
        }

        public int Inserir(Categoria c)
        {
            const string sql = @"INSERT INTO categorias (nome, descricao) VALUES (@nome, @desc);
                                 SELECT LAST_INSERT_ID();";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@nome", c.Nome.Trim());
            cmd.Parameters.AddWithValue("@desc", DbHelper.Valor(c.Descricao));
            c.IdCategoria = Convert.ToInt32(cmd.ExecuteScalar());
            AuditoriaDAO.Registrar("INSERIR", "categorias", c.IdCategoria, c.Nome);
            return c.IdCategoria;
        }

        public void Atualizar(Categoria c)
        {
            const string sql = "UPDATE categorias SET nome = @nome, descricao = @desc WHERE id_categoria = @id";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@nome", c.Nome.Trim());
            cmd.Parameters.AddWithValue("@desc", DbHelper.Valor(c.Descricao));
            cmd.Parameters.AddWithValue("@id", c.IdCategoria);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("ALTERAR", "categorias", c.IdCategoria, c.Nome);
        }

        public void Excluir(int id)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand("DELETE FROM categorias WHERE id_categoria = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("EXCLUIR", "categorias", id, null);
        }
    }
}
