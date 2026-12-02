using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class ClienteDAO
    {
        /// <summary>Pesquisa clientes por nome, CPF/CNPJ, e-mail ou cidade.</summary>
        public List<Cliente> Listar(string filtro = "", bool somenteAtivos = false)
        {
            const string sql = @"SELECT * FROM clientes
                                 WHERE (nome LIKE @f OR cpf_cnpj LIKE @f OR email LIKE @f OR cidade LIKE @f)
                                   AND (@ativos = 0 OR ativo = 1)
                                 ORDER BY nome";
            var lista = new List<Cliente>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@f", $"%{filtro}%");
            cmd.Parameters.AddWithValue("@ativos", somenteAtivos);
            using var r = cmd.ExecuteReader();
            while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        public int Inserir(Cliente c)
        {
            const string sql = @"INSERT INTO clientes (nome, cpf_cnpj, telefone, email, endereco, cidade, uf, ativo)
                                 VALUES (@nome, @doc, @tel, @email, @end, @cidade, @uf, @ativo);
                                 SELECT LAST_INSERT_ID();";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            PreencherParametros(cmd, c);
            c.IdCliente = Convert.ToInt32(cmd.ExecuteScalar());
            AuditoriaDAO.Registrar("INSERIR", "clientes", c.IdCliente, c.Nome);
            return c.IdCliente;
        }

        public void Atualizar(Cliente c)
        {
            const string sql = @"UPDATE clientes SET nome = @nome, cpf_cnpj = @doc, telefone = @tel, email = @email,
                                 endereco = @end, cidade = @cidade, uf = @uf, ativo = @ativo
                                 WHERE id_cliente = @id";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            PreencherParametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCliente);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("ALTERAR", "clientes", c.IdCliente, c.Nome);
        }

        public void Excluir(int id)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand("DELETE FROM clientes WHERE id_cliente = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("EXCLUIR", "clientes", id, null);
        }

        private static void PreencherParametros(MySqlCommand cmd, Cliente c)
        {
            cmd.Parameters.AddWithValue("@nome", c.Nome.Trim());
            cmd.Parameters.AddWithValue("@doc", DbHelper.Valor(c.CpfCnpj));
            cmd.Parameters.AddWithValue("@tel", DbHelper.Valor(c.Telefone));
            cmd.Parameters.AddWithValue("@email", DbHelper.Valor(c.Email));
            cmd.Parameters.AddWithValue("@end", DbHelper.Valor(c.Endereco));
            cmd.Parameters.AddWithValue("@cidade", DbHelper.Valor(c.Cidade));
            cmd.Parameters.AddWithValue("@uf", DbHelper.Valor(c.Uf?.ToUpperInvariant()));
            cmd.Parameters.AddWithValue("@ativo", c.Ativo);
        }

        private static Cliente Mapear(MySqlDataReader r) => new()
        {
            IdCliente = DbHelper.Int(r, "id_cliente"),
            Nome = DbHelper.Str(r, "nome"),
            CpfCnpj = DbHelper.Str(r, "cpf_cnpj"),
            Telefone = DbHelper.Str(r, "telefone"),
            Email = DbHelper.Str(r, "email"),
            Endereco = DbHelper.Str(r, "endereco"),
            Cidade = DbHelper.Str(r, "cidade"),
            Uf = DbHelper.Str(r, "uf"),
            Ativo = DbHelper.Bool(r, "ativo")
        };
    }
}
