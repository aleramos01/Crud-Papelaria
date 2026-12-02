using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class PromocaoDAO
    {
        public List<Promocao> Listar(string filtro = "")
        {
            const string sql = "SELECT * FROM promocoes WHERE nome LIKE @f ORDER BY data_inicio DESC";
            var lista = new List<Promocao>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@f", $"%{filtro}%");
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new Promocao
                {
                    IdPromocao = DbHelper.Int(r, "id_promocao"),
                    Nome = DbHelper.Str(r, "nome"),
                    Descricao = DbHelper.Str(r, "descricao"),
                    DataInicio = DbHelper.Data(r, "data_inicio"),
                    DataFim = DbHelper.Data(r, "data_fim"),
                    Ativa = DbHelper.Bool(r, "ativa")
                });
            return lista;
        }

        /// <summary>Produtos participantes da promoção (N:N Promoção-Produto).</summary>
        public List<PromocaoProduto> ListarProdutos(int idPromocao)
        {
            const string sql = @"SELECT pp.*, p.nome AS produto, p.preco_venda
                                 FROM promocao_produto pp JOIN produtos p ON p.id_produto = pp.id_produto
                                 WHERE pp.id_promocao = @id ORDER BY p.nome";
            var lista = new List<PromocaoProduto>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@id", idPromocao);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new PromocaoProduto
                {
                    IdPromocao = DbHelper.Int(r, "id_promocao"),
                    IdProduto = DbHelper.Int(r, "id_produto"),
                    Produto = DbHelper.Str(r, "produto"),
                    PrecoVenda = DbHelper.Dec(r, "preco_venda"),
                    PercentualDesconto = DbHelper.Dec(r, "percentual_desconto")
                });
            return lista;
        }

        /// <summary>
        /// Insere ou atualiza a promoção e substitui a lista de produtos, em uma transação.
        /// </summary>
        public int Salvar(Promocao p)
        {
            using var conexao = Conexao.ObterConexao();
            using var transacao = conexao.BeginTransaction();
            try
            {
                bool novo = p.IdPromocao == 0;
                string sql = novo
                    ? @"INSERT INTO promocoes (nome, descricao, data_inicio, data_fim, ativa)
                        VALUES (@nome, @desc, @ini, @fim, @ativa); SELECT LAST_INSERT_ID();"
                    : @"UPDATE promocoes SET nome = @nome, descricao = @desc, data_inicio = @ini,
                        data_fim = @fim, ativa = @ativa WHERE id_promocao = @id; SELECT @id;";
                using (var cmd = new MySqlCommand(sql, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@nome", p.Nome.Trim());
                    cmd.Parameters.AddWithValue("@desc", DbHelper.Valor(p.Descricao));
                    cmd.Parameters.AddWithValue("@ini", p.DataInicio.Date);
                    cmd.Parameters.AddWithValue("@fim", p.DataFim.Date);
                    cmd.Parameters.AddWithValue("@ativa", p.Ativa);
                    cmd.Parameters.AddWithValue("@id", p.IdPromocao);
                    p.IdPromocao = Convert.ToInt32(cmd.ExecuteScalar());
                }

                using (var cmd = new MySqlCommand("DELETE FROM promocao_produto WHERE id_promocao = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", p.IdPromocao);
                    cmd.ExecuteNonQuery();
                }

                const string sqlItem = @"INSERT INTO promocao_produto (id_promocao, id_produto, percentual_desconto)
                                         VALUES (@promo, @prod, @perc)";
                foreach (var item in p.Produtos)
                {
                    using var cmd = new MySqlCommand(sqlItem, conexao, transacao);
                    cmd.Parameters.AddWithValue("@promo", p.IdPromocao);
                    cmd.Parameters.AddWithValue("@prod", item.IdProduto);
                    cmd.Parameters.AddWithValue("@perc", item.PercentualDesconto);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar(novo ? "INSERIR" : "ALTERAR", "promocoes", p.IdPromocao,
                                       $"{p.Nome} ({p.Produtos.Count} produtos)", conexao, transacao);
                transacao.Commit();
                return p.IdPromocao;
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
            using var cmd = new MySqlCommand("DELETE FROM promocoes WHERE id_promocao = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("EXCLUIR", "promocoes", id, null);
        }
    }
}
