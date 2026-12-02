using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class FornecedorDAO
    {
        public List<Fornecedor> Listar(string filtro = "", bool somenteAtivos = false)
        {
            const string sql = @"SELECT * FROM fornecedores
                                 WHERE (razao_social LIKE @f OR nome_fantasia LIKE @f OR cnpj LIKE @f)
                                   AND (@ativos = 0 OR ativo = 1)
                                 ORDER BY razao_social";
            var lista = new List<Fornecedor>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@f", $"%{filtro}%");
            cmd.Parameters.AddWithValue("@ativos", somenteAtivos);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new Fornecedor
                {
                    IdFornecedor = DbHelper.Int(r, "id_fornecedor"),
                    RazaoSocial = DbHelper.Str(r, "razao_social"),
                    NomeFantasia = DbHelper.Str(r, "nome_fantasia"),
                    Cnpj = DbHelper.Str(r, "cnpj"),
                    Telefone = DbHelper.Str(r, "telefone"),
                    Email = DbHelper.Str(r, "email"),
                    Contato = DbHelper.Str(r, "contato"),
                    Ativo = DbHelper.Bool(r, "ativo")
                });
            return lista;
        }

        public int Inserir(Fornecedor f)
        {
            const string sql = @"INSERT INTO fornecedores (razao_social, nome_fantasia, cnpj, telefone, email, contato, ativo)
                                 VALUES (@razao, @fantasia, @cnpj, @tel, @email, @contato, @ativo);
                                 SELECT LAST_INSERT_ID();";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            PreencherParametros(cmd, f);
            f.IdFornecedor = Convert.ToInt32(cmd.ExecuteScalar());
            AuditoriaDAO.Registrar("INSERIR", "fornecedores", f.IdFornecedor, f.RazaoSocial);
            return f.IdFornecedor;
        }

        public void Atualizar(Fornecedor f)
        {
            const string sql = @"UPDATE fornecedores SET razao_social = @razao, nome_fantasia = @fantasia, cnpj = @cnpj,
                                 telefone = @tel, email = @email, contato = @contato, ativo = @ativo
                                 WHERE id_fornecedor = @id";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            PreencherParametros(cmd, f);
            cmd.Parameters.AddWithValue("@id", f.IdFornecedor);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("ALTERAR", "fornecedores", f.IdFornecedor, f.RazaoSocial);
        }

        public void Excluir(int id)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand("DELETE FROM fornecedores WHERE id_fornecedor = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("EXCLUIR", "fornecedores", id, null);
        }

        // ---------- Relacionamento N:N  Produto <-> Fornecedor ----------

        /// <summary>Lista os fornecedores que fornecem um produto.</summary>
        public List<ProdutoFornecedor> ListarPorProduto(int idProduto)
        {
            const string sql = @"SELECT pf.*, COALESCE(f.nome_fantasia, f.razao_social) AS fornecedor
                                 FROM produto_fornecedor pf
                                 JOIN fornecedores f ON f.id_fornecedor = pf.id_fornecedor
                                 WHERE pf.id_produto = @id
                                 ORDER BY pf.preco_compra";
            var lista = new List<ProdutoFornecedor>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@id", idProduto);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new ProdutoFornecedor
                {
                    IdProduto = DbHelper.Int(r, "id_produto"),
                    IdFornecedor = DbHelper.Int(r, "id_fornecedor"),
                    Fornecedor = DbHelper.Str(r, "fornecedor"),
                    PrecoCompra = DbHelper.Dec(r, "preco_compra"),
                    PrazoEntrega = DbHelper.IntNull(r, "prazo_entrega")
                });
            return lista;
        }

        /// <summary>Cria ou atualiza o vínculo produto-fornecedor (UPSERT).</summary>
        public void Vincular(ProdutoFornecedor pf)
        {
            const string sql = @"INSERT INTO produto_fornecedor (id_produto, id_fornecedor, preco_compra, prazo_entrega)
                                 VALUES (@p, @f, @preco, @prazo)
                                 ON DUPLICATE KEY UPDATE preco_compra = VALUES(preco_compra), prazo_entrega = VALUES(prazo_entrega)";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@p", pf.IdProduto);
            cmd.Parameters.AddWithValue("@f", pf.IdFornecedor);
            cmd.Parameters.AddWithValue("@preco", pf.PrecoCompra);
            cmd.Parameters.AddWithValue("@prazo", DbHelper.Valor(pf.PrazoEntrega));
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("VINCULAR", "produto_fornecedor", pf.IdProduto, $"Fornecedor {pf.IdFornecedor}");
        }

        public void Desvincular(int idProduto, int idFornecedor)
        {
            const string sql = "DELETE FROM produto_fornecedor WHERE id_produto = @p AND id_fornecedor = @f";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@p", idProduto);
            cmd.Parameters.AddWithValue("@f", idFornecedor);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("DESVINCULAR", "produto_fornecedor", idProduto, $"Fornecedor {idFornecedor}");
        }

        private static void PreencherParametros(MySqlCommand cmd, Fornecedor f)
        {
            cmd.Parameters.AddWithValue("@razao", f.RazaoSocial.Trim());
            cmd.Parameters.AddWithValue("@fantasia", DbHelper.Valor(f.NomeFantasia));
            cmd.Parameters.AddWithValue("@cnpj", f.Cnpj.Trim());
            cmd.Parameters.AddWithValue("@tel", DbHelper.Valor(f.Telefone));
            cmd.Parameters.AddWithValue("@email", DbHelper.Valor(f.Email));
            cmd.Parameters.AddWithValue("@contato", DbHelper.Valor(f.Contato));
            cmd.Parameters.AddWithValue("@ativo", f.Ativo);
        }
    }
}
