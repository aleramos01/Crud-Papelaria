using System.Security.Cryptography;
using System.Text;

namespace Papelaria.Utils
{
    /// <summary>Funções de segurança (hash de senha).</summary>
    public static class Seguranca
    {
        /// <summary>
        /// Gera o hash SHA-256 (hexadecimal minúsculo) da senha,
        /// compatível com a função SHA2(senha, 256) do MySQL.
        /// </summary>
        public static string GerarHash(string senha)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(senha ?? string.Empty));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
