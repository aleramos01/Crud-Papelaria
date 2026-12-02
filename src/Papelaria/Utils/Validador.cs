using System.Globalization;
using System.Text.RegularExpressions;

namespace Papelaria.Utils
{
    /// <summary>Validações de campos obrigatórios e formatos.</summary>
    public static class Validador
    {
        private static readonly CultureInfo Br = new("pt-BR");

        public static void Obrigatorio(string valor, string nomeCampo)
        {
            if (string.IsNullOrWhiteSpace(valor))
                throw new RegraNegocioException($"O campo \"{nomeCampo}\" é obrigatório.");
        }

        public static decimal Decimal(string valor, string nomeCampo, bool permiteZero = true)
        {
            Obrigatorio(valor, nomeCampo);
            if (!decimal.TryParse(valor.Replace("R$", "").Trim(), NumberStyles.Number, Br, out var d) || d < 0 || (!permiteZero && d == 0))
                throw new RegraNegocioException($"O campo \"{nomeCampo}\" deve ser um valor numérico válido{(permiteZero ? "" : " maior que zero")}.");
            return d;
        }

        public static int Inteiro(string valor, string nomeCampo, bool permiteZero = true)
        {
            Obrigatorio(valor, nomeCampo);
            if (!int.TryParse(valor.Trim(), out var i) || i < 0 || (!permiteZero && i == 0))
                throw new RegraNegocioException($"O campo \"{nomeCampo}\" deve ser um número inteiro válido{(permiteZero ? "" : " maior que zero")}.");
            return i;
        }

        public static void Email(string valor)
        {
            if (!string.IsNullOrWhiteSpace(valor) && !Regex.IsMatch(valor, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                throw new RegraNegocioException("E-mail em formato inválido.");
        }

        /// <summary>Aceita CPF (11 dígitos) ou CNPJ (14 dígitos), com ou sem máscara.</summary>
        public static void CpfCnpj(string valor, bool obrigatorio = false)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                if (obrigatorio) throw new RegraNegocioException("CPF/CNPJ é obrigatório.");
                return;
            }
            int digitos = Regex.Replace(valor, @"\D", "").Length;
            if (digitos != 11 && digitos != 14)
                throw new RegraNegocioException("CPF/CNPJ deve conter 11 (CPF) ou 14 (CNPJ) dígitos.");
        }

        public static string Texto(decimal valor) => valor.ToString("N2", Br);

        public static string NuloSeVazio(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
}
