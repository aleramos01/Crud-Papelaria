using System.Data;
using MySql.Data.MySqlClient;

namespace Papelaria.Database
{
    public static class DbHelper
    {
        public static string Str(IDataRecord r, string col) =>
            r[col] is DBNull ? null : r[col].ToString();

        public static int Int(IDataRecord r, string col) =>
            r[col] is DBNull ? 0 : Convert.ToInt32(r[col]);

        public static int? IntNull(IDataRecord r, string col) =>
            r[col] is DBNull ? null : Convert.ToInt32(r[col]);

        public static decimal Dec(IDataRecord r, string col) =>
            r[col] is DBNull ? 0m : Convert.ToDecimal(r[col]);

        public static bool Bool(IDataRecord r, string col) =>
            r[col] is not DBNull && Convert.ToBoolean(r[col]);

        public static DateTime Data(IDataRecord r, string col) =>
            r[col] is DBNull ? DateTime.MinValue : Convert.ToDateTime(r[col]);

        public static DateTime? DataNull(IDataRecord r, string col) =>
            r[col] is DBNull ? null : Convert.ToDateTime(r[col]);

        public static object Valor(object v) => v ?? DBNull.Value;

        public static DataTable Consultar(string sql, params MySqlParameter[] parametros)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddRange(parametros);
            using var da = new MySqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);
            return dt;
        }

        public static object Escalar(string sql, params MySqlParameter[] parametros)
        {
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddRange(parametros);
            return cmd.ExecuteScalar();
        }
    }
}
