using System.Text.RegularExpressions;
using FinancialPdfOcr.Models;

namespace FinancialPdfOcr.Extractors;

public class ReceiptExtractor : IFinancialDataExtractor
{
    public DocumentType SupportedType => DocumentType.Receipt;

    private static readonly string[] Keywords =
    {
        "fiş", "receipt", "makbuz", "kasa", "cashier", "pos",
        "ödeme", "payment", "nakit", "cash", "kredi kartı", "credit card",
        "toplam", "total", "yazar kasa", "z raporu",
        "kdv", "vat", "para üstü", "change"
    };

    public double CalculateMatchScore(string text)
    {
        var matchCount = ExtractionHelper.CountKeywords(text, Keywords);
        var hasReceiptNo = Regex.IsMatch(text, RegexPatterns.ReceiptNo, RegexOptions.IgnoreCase);
        var score = (double)matchCount / Keywords.Length;
        if (hasReceiptNo) score += 0.3;
        // Makbuzlar genelde kısa olur
        if (text.Length < 2000) score += 0.1;
        return Math.Min(score, 1.0);
    }

    public object Extract(string text)
    {
        var receipt = new ReceiptData
        {
            StoreName = ExtractStoreName(text),
            StoreAddress = ExtractionHelper.FindFirst(text,
                @"(?:Adres|Address)\s*[:\.]?\s*([^\n\r]+)"),
            TaxId = ExtractionHelper.FindFirst(text, RegexPatterns.TaxIdTr),
            ReceiptNumber = ExtractionHelper.FindFirst(text, RegexPatterns.ReceiptNo),
            Date = ExtractionHelper.FindDate(text),
            Time = ExtractionHelper.FindFirst(text, @"(\d{2}:\d{2}(?::\d{2})?)"),
            CashierName = ExtractionHelper.FindFirst(text,
                @"(?:Kasiyer|Cashier|Personel)\s*[:\.]?\s*([^\n\r]+)"),
            Items = ExtractItems(text),
            SubTotal = ExtractionHelper.FindAmount(text, RegexPatterns.SubTotal),
            TaxTotal = ExtractionHelper.FindAmount(text, RegexPatterns.TaxTotal),
            GrandTotal = ExtractionHelper.FindAmount(text, RegexPatterns.GrandTotal),
            Currency = DetectCurrency(text),
            PaymentMethod = DetectPaymentMethod(text),
            CardLastFourDigits = ExtractionHelper.FindFirst(text,
                @"(?:Kart\s*No|Card)\s*[:\.]?\s*\*{4,}\s*(\d{4})")
        };

        return receipt;
    }

    private static string? ExtractStoreName(string text)
    {
        // İlk satır genelde mağaza adıdır
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length > 0)
        {
            var firstLine = lines[0].Trim();
            if (firstLine.Length > 2 && firstLine.Length < 100)
                return firstLine;
        }

        return ExtractionHelper.FindFirst(text,
            @"(?:Mağaza|Store|İşyeri|Firma)\s*(?:Adı|Name)?\s*[:\.]?\s*([^\n\r]+)");
    }

    private static List<LineItem> ExtractItems(string text)
    {
        var items = new List<LineItem>();

        // Makbuz kalemi: Ürün adı  miktar x fiyat = toplam  veya  Ürün adı  toplam
        var pattern1 = @"(.{3,40}?)\s+(\d+(?:[.,]\d+)?)\s*[xX×]\s*(\d+(?:[.,]\d+)?)\s+(\d+(?:[.,]\d+)?)";
        var matches = Regex.Matches(text, pattern1, RegexOptions.Multiline);

        foreach (Match match in matches)
        {
            items.Add(new LineItem
            {
                RowNumber = items.Count + 1,
                Description = match.Groups[1].Value.Trim(),
                Quantity = ExtractionHelper.ParseDecimal(match.Groups[2].Value),
                UnitPrice = ExtractionHelper.ParseDecimal(match.Groups[3].Value),
                TotalAmount = ExtractionHelper.ParseDecimal(match.Groups[4].Value)
            });
        }

        // Eğer yukarıdaki desen eşleşmezse, basit format dene: Ürün adı   Fiyat
        if (items.Count == 0)
        {
            var pattern2 = @"^(.{3,40}?)\s{2,}(\*?\d+(?:[.,]\d{2}))$";
            matches = Regex.Matches(text, pattern2, RegexOptions.Multiline);

            foreach (Match match in matches)
            {
                var desc = match.Groups[1].Value.Trim();
                // Başlık ve toplam satırlarını atla
                if (IsHeaderOrTotalLine(desc)) continue;

                items.Add(new LineItem
                {
                    RowNumber = items.Count + 1,
                    Description = desc,
                    Quantity = 1,
                    TotalAmount = ExtractionHelper.ParseDecimal(match.Groups[2].Value.TrimStart('*'))
                });
            }
        }

        return items;
    }

    private static bool IsHeaderOrTotalLine(string text)
    {
        var lower = text.ToLowerInvariant();
        string[] skipWords = { "toplam", "total", "kdv", "vat", "ara toplam", "sub total", "nakit", "cash", "kart", "card" };
        return skipWords.Any(w => lower.Contains(w));
    }

    private static string DetectPaymentMethod(string text)
    {
        var lower = text.ToLowerInvariant();
        if (lower.Contains("kredi kartı") || lower.Contains("credit card")) return "Kredi Kartı";
        if (lower.Contains("banka kartı") || lower.Contains("debit card")) return "Banka Kartı";
        if (lower.Contains("nakit") || lower.Contains("cash")) return "Nakit";
        if (lower.Contains("havale") || lower.Contains("transfer")) return "Havale/EFT";
        return "Bilinmiyor";
    }

    private static string DetectCurrency(string text)
    {
        if (Regex.IsMatch(text, @"(?:TL|₺|TRY)", RegexOptions.IgnoreCase)) return "TRY";
        if (Regex.IsMatch(text, @"(?:USD|\$)", RegexOptions.IgnoreCase)) return "USD";
        if (Regex.IsMatch(text, @"(?:EUR|€)", RegexOptions.IgnoreCase)) return "EUR";
        return "TRY";
    }
}
