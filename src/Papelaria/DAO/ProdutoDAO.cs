using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class ProdutoDAO
    {
        /// <summary>
        /// Subconsulta que obtém o maior desconto entre as promoções vigentes do produto.
        /// Reutilizada na listagem e no registro de venda.
        /// </summary>
        public const string SqlDescontoVigente = @"
            COALESCE((SELECT MAX(pp.percentual_desconto)
                      FROM promocao_produto pp
                      JOIN promocoes pr ON pr.id_promocao = pp.id_promocao
                      WHERE pp.id_produto = p.id_produto
                        AND pr.ativa = 1
                        AND CURDATE() BETWEEN pr.data_inicio AND pr.data_fim), 0)";

        private const string SqlBase = @"
            SELECT p.*, c.nome AS categoria,
                   COALESCE(e.quantidade, 0) AS quantidade,
                   COALESCE(e.estoque_minimo, 0) AS estoque_minimo,
                   e.localizacao,
                   " + SqlDescontoVigente + @" AS desconto
            FROM produtos p
            JOIN categorias c ON c.id_categoria = p.id_categoria
            LEFT JOIN estoque e ON e.id_produto = p.id_produto ";

        /// <summary>
        /// Pesquisa produtos por nome/código, com filtro opcional por categoria
        /// e opção de retornar apenas produtos com estoque baixo.
        /// </summary>
        public List<Produto> Listar(string filtro = "", int? idCategoria = null,
                                    bool somenteEstoqueBaixo = false, bool somenteAtivos = false)
        {
            string sql = SqlBase + @"
                WHERE (p.nome LIKE @f OR p.codigo_barras LIKE @f OR p.descricao LIKE @f)
                  AND (@cat IS NULL OR p.id_categoria = @cat)
                  AND (@baixo = 0 OR COALESCE(e.quantidade,0) <= COALESCE(e.estoque_minimo,0))
                  AND (@ativos = 0 OR p.ativo = 1)
                ORDER BY p.nome";
            var lista = new List<Produto>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@f", $"%{filtro}%");
            cmd.Parameters.AddWithValue("@cat", DbHelper.Valor(idCategoria));
            cmd.Parameters.AddWithValue("@baixo", somenteEstoqueBaixo);
            cmd.Parameters.AddWithValue("@ativos", somenteAtivos);
            using var r = cmd.ExecuteReader();
            while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        public Produto ObterPorId(int id)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(SqlBase + " WHERE p.id_produto = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Mapear(r) : null;
        }

        /// <summary>
        /// Insere o produto e cria seu registro de estoque na mesma transação.
        /// A quantidade inicial (se houver) gera uma movimentação de ENTRADA.
        /// </summary>
        public int Inserir(Produto p, int quantidadeInicial, int idUsuario)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                const string sql = @"INSERT INTO produtos (codigo_barras, nome, descricao, id_categoria, preco_custo, preco_venda, unidade, ativo)
                                     VALUES (@cod, @nome, @desc, @cat, @custo, @venda, @un, @ativo);
                                     SELECT LAST_INSERT_ID();";
                using (var cmd = new MySqlCommand(sql, conexao, transacao))
                {
                    PreencherParametros(cmd, p);
                    p.IdProduto = Convert.ToInt32(cmd.ExecuteScalar());
                }

                const string sqlEstoque = @"INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao)
                                            VALUES (@id, 0, @min, @loc)";
                using (var cmd = new MySqlCommand(sqlEstoque, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", p.IdProduto);
                    cmd.Parameters.AddWithValue("@min", p.EstoqueMinimo);
                    cmd.Parameters.AddWithValue("@loc", DbHelper.Valor(p.Localizacao));
                    cmd.ExecuteNonQuery();
                }

                if (quantidadeInicial > 0)
                    EstoqueDAO.Movimentar(conexao, transacao, p.IdProduto, TipoMovimentacao.ENTRADA,
                                          quantidadeInicial, "Estoque inicial do cadastro", idUsuario);

                AuditoriaDAO.Registrar("INSERIR", "produtos", p.IdProduto, p.Nome, conexao, transacao);
                transacao.Commit();
                return p.IdProduto;
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Atualiza dados do produto e parâmetros de estoque (mínimo/localização).
        /// O saldo só é alterado via movimentação de estoque.</summary>
        public void Atualizar(Produto p)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                const string sql = @"UPDATE produtos SET codigo_barras = @cod, nome = @nome, descricao = @desc,
                                     id_categoria = @cat, preco_custo = @custo, preco_venda = @venda,
                                     unidade = @un, ativo = @ativo
                                     WHERE id_produto = @id";
                using (var cmd = new MySqlCommand(sql, conexao, transacao))
                {
                    PreencherParametros(cmd, p);
                    cmd.Parameters.AddWithValue("@id", p.IdProduto);
                    cmd.ExecuteNonQuery();
                }

                const string sqlEstoque = @"INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao)
                                            VALUES (@id, 0, @min, @loc)
                                            ON DUPLICATE KEY UPDATE estoque_minimo = @min, localizacao = @loc";
                using (var cmd = new MySqlCommand(sqlEstoque, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", p.IdProduto);
                    cmd.Parameters.AddWithValue("@min", p.EstoqueMinimo);
                    cmd.Parameters.AddWithValue("@loc", DbHelper.Valor(p.Localizacao));
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar("ALTERAR", "produtos", p.IdProduto, p.Nome, conexao, transacao);
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        public void Excluir(int id)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand("DELETE FROM produtos WHERE id_produto = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("EXCLUIR", "produtos", id, null);
        }

        private static void PreencherParametros(MySqlCommand cmd, Produto p)
        {
            cmd.Parameters.AddWithValue("@cod", DbHelper.Valor(p.CodigoBarras));
            cmd.Parameters.AddWithValue("@nome", p.Nome.Trim());
            cmd.Parameters.AddWithValue("@desc", DbHelper.Valor(p.Descricao));
            cmd.Parameters.AddWithValue("@cat", p.IdCategoria);
            cmd.Parameters.AddWithValue("@custo", p.PrecoCusto);
            cmd.Parameters.AddWithValue("@venda", p.PrecoVenda);
            cmd.Parameters.AddWithValue("@un", string.IsNullOrWhiteSpace(p.Unidade) ? "UN" : p.Unidade.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@ativo", p.Ativo);
        }

        private static Produto Mapear(MySqlDataReader r) => new()
        {
            IdProduto = DbHelper.Int(r, "id_produto"),
            CodigoBarras = DbHelper.Str(r, "codigo_barras"),
            Nome = DbHelper.Str(r, "nome"),
            Descricao = DbHelper.Str(r, "descricao"),
            IdCategoria = DbHelper.Int(r, "id_categoria"),
            Categoria = DbHelper.Str(r, "categoria"),
            PrecoCusto = DbHelper.Dec(r, "preco_custo"),
            PrecoVenda = DbHelper.Dec(r, "preco_venda"),
            Unidade = DbHelper.Str(r, "unidade"),
            Ativo = DbHelper.Bool(r, "ativo"),
            Quantidade = DbHelper.Int(r, "quantidade"),
            EstoqueMinimo = DbHelper.Int(r, "estoque_minimo"),
            Localizacao = DbHelper.Str(r, "localizacao"),
            DescontoPromocao = DbHelper.Dec(r, "desconto")
        };
    }
}
