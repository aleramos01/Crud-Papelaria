using System.Data;
using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Utils;

namespace Papelaria.DAO
{
    /// <summary>Registra e consulta a auditoria das operações do sistema.</summary>
    public class AuditoriaDAO
    {
        /// <summary>
        /// Registra uma operação. Pode participar de uma transação existente
        /// (conexao/transacao) para que o log só seja gravado se a operação for confirmada.
        /// Falhas de auditoria fora de transação não interrompem o fluxo do usuário.
        /// </summary>
        public static void Registrar(string acao, string tabela, int? idRegistro, string detalhes,
                                     MySqlConnection conexao = null, MySqlTransaction transacao = null)
        {
            const string sql = @"INSERT INTO auditoria (id_usuario, acao, tabela, id_registro, detalhes)
                                 VALUES (@usuario, @acao, @tabela, @registro, @detalhes)";
            if (conexao != null)
            {
                Executar(conexao, transacao);
                return;
            }
            try
            {
                using var c = Conexao.ObterConexao();
                Executar(c, null);
            }
            catch
            {
                // A auditoria é complementar: um erro nela não deve impedir a operação principal.
            }

            void Executar(MySqlConnection c, MySqlTransaction t)
            {
                using var cmd = new MySqlCommand(sql, c, t);
                cmd.Parameters.AddWithValue("@usuario", Sessao.IdUsuario == 0 ? DBNull.Value : Sessao.IdUsuario);
                cmd.Parameters.AddWithValue("@acao", acao);
                cmd.Parameters.AddWithValue("@tabela", tabela);
                cmd.Parameters.AddWithValue("@registro", DbHelper.Valor(idRegistro));
                cmd.Parameters.AddWithValue("@detalhes", DbHelper.Valor(detalhes?.Length > 500 ? detalhes[..500] : detalhes));
                cmd.ExecuteNonQuery();
            }
        }

        public DataTable Listar(DateTime inicio, DateTime fim, string filtro)
        {
            const string sql = @"
                SELECT a.id_auditoria AS Id, a.data_hora AS DataHora, u.login AS Usuario,
                       a.acao AS Acao, a.tabela AS Tabela, a.id_registro AS Registro, a.detalhes AS Detalhes
                FROM auditoria a
                LEFT JOIN usuarios u ON u.id_usuario = a.id_usuario
                WHERE a.data_hora >= @inicio AND a.data_hora < @fim
                  AND (@filtro = '' OR a.acao LIKE @like OR a.tabela LIKE @like OR a.detalhes LIKE @like OR u.login LIKE @like)
                ORDER BY a.id_auditoria DESC
                LIMIT 1000";
            return DbHelper.Consultar(sql,
                new MySqlParameter("@inicio", inicio.Date),
                new MySqlParameter("@fim", fim.Date.AddDays(1)),
                new MySqlParameter("@filtro", filtro ?? ""),
                new MySqlParameter("@like", $"%{filtro}%"));
        }
    }
}
