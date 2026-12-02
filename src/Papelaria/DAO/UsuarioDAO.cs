using MySql.Data.MySqlClient;
using Papelaria.Database;
using Papelaria.Models;
using Papelaria.Utils;

namespace Papelaria.DAO
{
    public class UsuarioDAO
    {
        /// <summary>Retorna o usuário se login/senha conferirem e ele estiver ativo; caso contrário, null.</summary>
        public Usuario Autenticar(string login, string senha)
        {
            const string sql = @"SELECT * FROM usuarios
                                 WHERE login = @login AND senha_hash = @hash AND ativo = 1";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@login", login.Trim());
            cmd.Parameters.AddWithValue("@hash", Seguranca.GerarHash(senha));
            using var r = cmd.ExecuteReader();
            return r.Read() ? Mapear(r) : null;
        }

        public List<Usuario> Listar(string filtro = "")
        {
            const string sql = @"SELECT * FROM usuarios
                                 WHERE nome LIKE @f OR login LIKE @f
                                 ORDER BY nome";
            var lista = new List<Usuario>();
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@f", $"%{filtro}%");
            using var r = cmd.ExecuteReader();
            while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        public int Inserir(Usuario u, string senha)
        {
            const string sql = @"INSERT INTO usuarios (nome, login, senha_hash, perfil, ativo)
                                 VALUES (@nome, @login, @hash, @perfil, @ativo);
                                 SELECT LAST_INSERT_ID();";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            PreencherParametros(cmd, u);
            cmd.Parameters.AddWithValue("@hash", Seguranca.GerarHash(senha));
            u.IdUsuario = Convert.ToInt32(cmd.ExecuteScalar());
            AuditoriaDAO.Registrar("INSERIR", "usuarios", u.IdUsuario, $"Usuário {u.Login} ({u.Perfil})");
            return u.IdUsuario;
        }

        /// <summary>Atualiza o usuário. Se <paramref name="novaSenha"/> for vazia, mantém a senha atual.</summary>
        public void Atualizar(Usuario u, string novaSenha)
        {
            bool trocarSenha = !string.IsNullOrWhiteSpace(novaSenha);
            string sql = @"UPDATE usuarios SET nome = @nome, login = @login, perfil = @perfil, ativo = @ativo"
                       + (trocarSenha ? ", senha_hash = @hash" : "")
                       + " WHERE id_usuario = @id";
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand(sql, conexao);
            PreencherParametros(cmd, u);
            cmd.Parameters.AddWithValue("@id", u.IdUsuario);
            if (trocarSenha) cmd.Parameters.AddWithValue("@hash", Seguranca.GerarHash(novaSenha));
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("ALTERAR", "usuarios", u.IdUsuario, $"Usuário {u.Login}{(trocarSenha ? " (senha alterada)" : "")}");
        }

        public void Excluir(int id)
        {
            if (id == Sessao.IdUsuario)
                throw new RegraNegocioException("Você não pode excluir o próprio usuário logado.");
            using var conexao = Conexao.ObterConexao();
            using var cmd = new MySqlCommand("DELETE FROM usuarios WHERE id_usuario = @id", conexao);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar("EXCLUIR", "usuarios", id, null);
        }

        private static void PreencherParametros(MySqlCommand cmd, Usuario u)
        {
            cmd.Parameters.AddWithValue("@nome", u.Nome.Trim());
            cmd.Parameters.AddWithValue("@login", u.Login.Trim());
            cmd.Parameters.AddWithValue("@perfil", u.Perfil.ToString());
            cmd.Parameters.AddWithValue("@ativo", u.Ativo);
        }

        private static Usuario Mapear(MySqlDataReader r) => new()
        {
            IdUsuario = DbHelper.Int(r, "id_usuario"),
            Nome = DbHelper.Str(r, "nome"),
            Login = DbHelper.Str(r, "login"),
            SenhaHash = DbHelper.Str(r, "senha_hash"),
            Perfil = Enum.Parse<PerfilUsuario>(DbHelper.Str(r, "perfil")),
            Ativo = DbHelper.Bool(r, "ativo"),
            CriadoEm = DbHelper.Data(r, "criado_em")
        };
    }
}
