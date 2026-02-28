using System.Globalization;
using System.Text.RegularExpressions;

namespace FinancialPdfOcr.Extractors;

internal static class ExtractionHelper
{
    /// <summary>
    /// Regex ile ilk eşleşmeyi döner
    /// </summary>
    public static string? FindFirst(string text, string pattern, RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.Multiline)
    {
        var match = Regex.Match(text, pattern, options);
        return match.Success ? match.Groups[match.Groups.Count > 1 ? 1 : 0].Value.Trim() : null;
    }

    /// <summary>
    /// Bir label'dan sonra gelen değeri yakalar
    /// </summary>
    public static string? FindAfterLabel(string text, string labelPattern, string? valuePattern = null)
    {
        valuePattern ??= @"(.+)";
        var fullPattern = labelPattern + @"\s*" + valuePattern;
        return FindFirst(text, fullPattern);
    }

    /// <summary>
    /// Bir label'dan sonra gelen para miktarını çıkarır
    /// </summary>
    public static decimal? FindAmount(string text, string labelPattern)
    {
        var fullPattern = labelPattern + @"\s*" + RegexPatterns.MoneyValue;
        var value = FindFirst(text, fullPattern);
        return ParseDecimal(value);
    }

    /// <summary>
    /// Türkçe ve İngilizce formatlarla ondalık sayıyı parse eder
    /// 1.234,56 (TR) veya 1,234.56 (EN) desteklenir
    /// </summary>
    public static decimal? ParseDecimal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        value = value.Trim().Replace(" ", "");

        // Türkçe format: 1.234,56
        if (value.Contains(',') && value.IndexOf(',') > value.LastIndexOf('.'))
        {
            value = value.Replace(".", "").Replace(",", ".");
        }
        // İngilizce format: 1,234.56
        else if (value.Contains('.') && value.IndexOf('.') > value.LastIndexOf(','))
        {
            value = value.Replace(",", "");
        }
        // Sadece virgül var: 1234,56
        else if (value.Contains(',') && !value.Contains('.'))
        {
            value = value.Replace(",", ".");
        }

        if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
            return result;

        return null;
    }

    /// <summary>
    /// Metindeki ilk tarihi bulur
    /// </summary>
    public static string? FindDate(string text, string? labelPattern = null)
    {
        var searchText = text;

        if (labelPattern != null)
        {
            var match = Regex.Match(text, labelPattern + @"\s*(.{8,20})", RegexOptions.IgnoreCase);
            if (match.Success)
                searchText = match.Groups[1].Value;
            else
                return null;
        }

        // dd/MM/yyyy veya dd.MM.yyyy
        var dateMatch = Regex.Match(searchText, RegexPatterns.DateDMY);
        if (dateMatch.Success)
            return dateMatch.Value;

        // yyyy-MM-dd
        dateMatch = Regex.Match(searchText, RegexPatterns.DateYMD);
        if (dateMatch.Success)
            return dateMatch.Value;

        // Türkçe: 15 Ocak 2024
        dateMatch = Regex.Match(searchText, RegexPatterns.DateTurkish);
        if (dateMatch.Success)
            return dateMatch.Value;

        return null;
    }

    /// <summary>
    /// IBAN bulur
    /// </summary>
    public static string? FindIBAN(string text)
    {
        var match = Regex.Match(text, RegexPatterns.IBAN, RegexOptions.IgnoreCase);
        return match.Success ? Regex.Replace(match.Value, @"\s+", "") : null;
    }

    /// <summary>
    /// Tüm eşleşmeleri döner
    /// </summary>
    public static List<string> FindAll(string text, string pattern, RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.Multiline)
    {
        return Regex.Matches(text, pattern, options)
            .Select(m => m.Groups.Count > 1 ? m.Groups[1].Value.Trim() : m.Value.Trim())
            .ToList();
    }

    /// <summary>
    /// Belirli anahtar kelimelerin metinde kaç kez geçtiğini sayar
    /// </summary>
    public static int CountKeywords(string text, string[] keywords)
    {
        text = text.ToLowerInvariant();
        return keywords.Count(k => text.Contains(k.ToLowerInvariant()));
    }
}
