using MySql.Data.MySqlClient;

namespace Papelaria.Utils
{
    /// <summary>Padroniza mensagens e o tratamento de exceções exibido ao usuário.</summary>
    public static class Mensagem
    {
        public static void Info(string texto) =>
            MessageBox.Show(texto, "Papelaria", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Aviso(string texto) =>
            MessageBox.Show(texto, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool Confirmar(string texto) =>
            MessageBox.Show(texto, "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>Traduz exceções comuns do MySQL para mensagens amigáveis.</summary>
        public static void Erro(Exception ex)
        {
            string texto = ex switch
            {
                RegraNegocioException r => r.Message,
                MySqlException m when m.Number == 1062 => "Já existe um registro com esse valor (campo único duplicado).",
                MySqlException m when m.Number == 1451 => "Não é possível excluir: o registro está sendo usado em outras tabelas.",
                MySqlException m when m.Number == 1452 => "Registro relacionado não encontrado (chave estrangeira inválida).",
                MySqlException m when m.Number == 3819 => "Valor inválido: uma restrição do banco foi violada.",
                MySqlException m when m.Number == 1042 || m.Number == 0 => "Não foi possível conectar ao MySQL.\n" + m.Message,
                _ => "Ocorreu um erro inesperado:\n" + ex.Message
            };
            var icone = ex is RegraNegocioException ? MessageBoxIcon.Warning : MessageBoxIcon.Error;
            MessageBox.Show(texto, "Erro", MessageBoxButtons.OK, icone);
        }
    }

    /// <summary>Exceção usada para violações de regras de negócio (ex.: estoque insuficiente).</summary>
    public class RegraNegocioException : Exception
    {
        public RegraNegocioException(string mensagem) : base(mensagem) { }
    }
}
