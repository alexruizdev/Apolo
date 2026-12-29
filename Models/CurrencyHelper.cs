using System.Globalization;

namespace Models
{
    public static class CurrencyHelper
    {
        public const string DefaultCurrencyCode = "EUR";

        public static IReadOnlyList<CurrencyOption> SupportedCurrencies { get; } =
        [
            new CurrencyOption { Code = "EUR", Symbol = "€", DisplayName = "Euro (€)" },
            new CurrencyOption { Code = "USD", Symbol = "$", DisplayName = "US Dollar ($)" },
            new CurrencyOption { Code = "GBP", Symbol = "£", DisplayName = "British Pound (£)" },
            new CurrencyOption { Code = "CHF", Symbol = "CHF", DisplayName = "Swiss Franc (CHF)" },
            new CurrencyOption { Code = "JPY", Symbol = "¥", DisplayName = "Japanese Yen (¥)" },
            new CurrencyOption { Code = "CAD", Symbol = "CA$", DisplayName = "Canadian Dollar (CA$)" },
            new CurrencyOption { Code = "AUD", Symbol = "A$", DisplayName = "Australian Dollar (A$)" },
            new CurrencyOption { Code = "MXN", Symbol = "MX$", DisplayName = "Mexican Peso (MX$)" },
            new CurrencyOption { Code = "BRL", Symbol = "R$", DisplayName = "Brazilian Real (R$)" }
        ];

        public static CurrencyOption GetOption(string? currencyCode)
        {
            if (!string.IsNullOrWhiteSpace(currencyCode))
            {
                var match = SupportedCurrencies.FirstOrDefault(
                    c => string.Equals(c.Code, currencyCode.Trim(), StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    return match;
                }
            }

            return SupportedCurrencies[0];
        }

        public static string NormalizeCode(string? currencyCode)
            => GetOption(currencyCode).Code;

        public static string GetSymbol(string? currencyCode)
            => GetOption(currencyCode).Symbol;

        public static NumberFormatInfo GetNumberFormat(string? currencyCode, CultureInfo? baseCulture = null)
        {
            var numberFormat = (NumberFormatInfo)(baseCulture ?? CultureInfo.CurrentCulture).NumberFormat.Clone();
            numberFormat.CurrencySymbol = GetSymbol(currencyCode);
            return numberFormat;
        }

        public static string Format(decimal amount, string? currencyCode, CultureInfo? baseCulture = null)
            => amount.ToString("C2", GetNumberFormat(currencyCode, baseCulture));

        public static string Format(double amount, string? currencyCode, CultureInfo? baseCulture = null)
            => amount.ToString("C2", GetNumberFormat(currencyCode, baseCulture));

        public static string GetPlaceholder(string? currencyCode)
            => $"{GetSymbol(currencyCode)}-.--";
    }
}
