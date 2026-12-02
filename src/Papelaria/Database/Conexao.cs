using System.Configuration;
using MySql.Data.MySqlClient;

namespace Papelaria.Database
{
    /// <summary>
    /// Classe responsável por fornecer conexões com o banco MySQL.
    /// A string de conexão fica no App.config (chave "Papelaria"),
    /// assim é possível trocar servidor/usuário/senha sem recompilar.
    /// </summary>
    public static class Conexao
    {
        private static string _connectionString;

        public static string ConnectionString
        {
            get
            {
                if (_connectionString == null)
                {
                    var cs = ConfigurationManager.ConnectionStrings["Papelaria"];
                    _connectionString = cs?.ConnectionString
                        ?? "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=;CharSet=utf8mb4;";
                }
                return _connectionString;
            }
        }

        /// <summary>Cria e abre uma nova conexão. Quem chama deve descartá-la (using).</summary>
        public static MySqlConnection ObterConexao()
        {
            var conexao = new MySqlConnection(ConnectionString);
            conexao.Open();
            return conexao;
        }

        /// <summary>Testa se é possível conectar ao banco.</summary>
        public static bool TestarConexao(out string erro)
        {
            try
            {
                using var conexao = ObterConexao();
                erro = null;
                return true;
            }
            catch (Exception ex)
            {
                erro = ex.Message;
                return false;
            }
        }
    }
}
