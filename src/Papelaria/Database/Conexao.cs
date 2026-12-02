using System.Configuration;
using MySql.Data.MySqlClient;

namespace Papelaria.Database
{
    public static class Conexao
    {
        private static string _connectionString;

        public static string ConnectionString
        {
            get
            {
                // a string de conexão fica no App.config
                if (_connectionString == null)
                {
                    var cs = ConfigurationManager.ConnectionStrings["Papelaria"];
                    _connectionString = cs?.ConnectionString
                        ?? "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=;CharSet=utf8mb4;";
                }
                return _connectionString;
            }
        }

        public static MySqlConnection ObterConexao()
        {
            var conexao = new MySqlConnection(ConnectionString);
            conexao.Open();
            return conexao;
        }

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
