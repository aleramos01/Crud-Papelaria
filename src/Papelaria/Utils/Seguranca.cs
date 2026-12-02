using System.Security.Cryptography;
using System.Text;

namespace Papelaria.Utils
{
    public static class Seguranca
    {
        public static string GerarHash(string senha)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(senha ?? string.Empty));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
