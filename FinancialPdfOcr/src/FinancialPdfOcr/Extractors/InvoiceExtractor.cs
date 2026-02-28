using System.Text.RegularExpressions;
using FinancialPdfOcr.Models;

namespace FinancialPdfOcr.Extractors;

public class InvoiceExtractor : IFinancialDataExtractor
{
    public DocumentType SupportedType => DocumentType.Invoice;

    private static readonly string[] Keywords =
    {
        "fatura", "invoice", "e-fatura", "e-arşiv", "irsaliye",
        "fatura no", "invoice no", "fatura tarihi", "invoice date",
        "satıcı", "seller", "alıcı", "buyer", "müşteri",
        "kdv", "vat", "matrah", "vergi", "tax"
    };

    public double CalculateMatchScore(string text)
    {
        var matchCount = ExtractionHelper.CountKeywords(text, Keywords);
        var hasInvoiceNo = Regex.IsMatch(text, RegexPatterns.InvoiceNumber, RegexOptions.IgnoreCase);
        var score = (double)matchCount / Keywords.Length;
        if (hasInvoiceNo) score += 0.3;
        return Math.Min(score, 1.0);
    }

    public object Extract(string text)
    {
        var invoice = new InvoiceData
        {
            InvoiceNumber = ExtractionHelper.FindFirst(text, RegexPatterns.InvoiceNumber),
            InvoiceDate = ExtractionHelper.FindDate(text, RegexPatterns.InvoiceDate)
                          ?? ExtractionHelper.FindDate(text, @"(?:Tarih|Date)\s*[:\.]?\s*"),
            InvoiceType = DetectInvoiceType(text),
            Seller = ExtractParty(text, "seller"),
            Buyer = ExtractParty(text, "buyer"),
            SubTotal = ExtractionHelper.FindAmount(text, RegexPatterns.SubTotal),
            TaxTotal = ExtractionHelper.FindAmount(text, RegexPatterns.TaxTotal),
            GrandTotal = ExtractionHelper.FindAmount(text, RegexPatterns.GrandTotal),
            Currency = DetectCurrency(text),
            LineItems = ExtractLineItems(text),
            Payment = ExtractPaymentInfo(text),
            Notes = ExtractionHelper.FindAfterLabel(text, @"(?:Not|Açıklama|Notes?|Description)\s*[:\.]?\s*")
        };

        return invoice;
    }

    private static string DetectInvoiceType(string text)
    {
        var lower = text.ToLowerInvariant();
        if (lower.Contains("e-fatura")) return "E-Fatura";
        if (lower.Contains("e-arşiv")) return "E-Arşiv";
        if (lower.Contains("irsaliye")) return "İrsaliyeli Fatura";
        if (lower.Contains("proforma")) return "Proforma";
        return "Fatura";
    }

    private static PartyInfo ExtractParty(string text, string role)
    {
        var info = new PartyInfo();

        // Vergi no / VKN çıkar
        var taxIds = ExtractionHelper.FindAll(text, RegexPatterns.TaxIdTr);

        if (role == "seller" && taxIds.Count > 0)
            info.TaxId = taxIds[0];
        else if (role == "buyer" && taxIds.Count > 1)
            info.TaxId = taxIds[1];
        else if (taxIds.Count > 0)
            info.TaxId = taxIds[0];

        // Vergi dairesi
        info.TaxOffice = ExtractionHelper.FindFirst(text,
            @"(?:Vergi\s*Dairesi|Tax\s*Office)\s*[:\.]?\s*([^\n\r]+)");

        // İsim çıkarma
        if (role == "seller")
        {
            info.Name = ExtractionHelper.FindFirst(text,
                @"(?:Satıcı|Seller|Tedarikçi|Firma)\s*(?:Unvan[ıi]?)?\s*[:\.]?\s*([^\n\r]+)");
        }
        else
        {
            info.Name = ExtractionHelper.FindFirst(text,
                @"(?:Alıcı|Buyer|Müşteri|Customer)\s*(?:Unvan[ıi]?)?\s*[:\.]?\s*([^\n\r]+)");
        }

        // Telefon
        info.Phone = ExtractionHelper.FindFirst(text,
            @"(?:Tel|Phone|Telefon)\s*[:\.]?\s*([\d\s\(\)\+\-]+)");

        // Email
        info.Email = ExtractionHelper.FindFirst(text,
            @"[\w\.\-]+@[\w\.\-]+\.\w{2,}");

        return info;
    }

    private static List<LineItem> ExtractLineItems(string text)
    {
        var items = new List<LineItem>();
        // Kalem satırları: numara, açıklama, miktar, birim fiyat, tutar
        var pattern = @"(\d{1,3})\s+(.{5,50}?)\s+(\d+(?:[.,]\d+)?)\s+(?:(Adet|Kg|Lt|M2|M3|Paket|Kutu|pcs|unit)\s+)?(\d+(?:[.,]\d+)?)\s+(\d+(?:[.,]\d+)?)";
        var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);

        foreach (Match match in matches)
        {
            items.Add(new LineItem
            {
                RowNumber = int.TryParse(match.Groups[1].Value, out var rn) ? rn : items.Count + 1,
                Description = match.Groups[2].Value.Trim(),
                Quantity = ExtractionHelper.ParseDecimal(match.Groups[3].Value),
                Unit = match.Groups[4].Success ? match.Groups[4].Value : null,
                UnitPrice = ExtractionHelper.ParseDecimal(match.Groups[5].Value),
                TotalAmount = ExtractionHelper.ParseDecimal(match.Groups[6].Value)
            });
        }

        return items;
    }

    private static PaymentInfo ExtractPaymentInfo(string text)
    {
        return new PaymentInfo
        {
            IBAN = ExtractionHelper.FindIBAN(text),
            BankName = ExtractionHelper.FindFirst(text,
                @"(?:Banka|Bank)\s*(?:Adı|Name)?\s*[:\.]?\s*([^\n\r]+)"),
            AccountNumber = ExtractionHelper.FindFirst(text, RegexPatterns.BankAccountNo),
            DueDate = ExtractionHelper.FindDate(text, @"(?:Vade\s*Tarihi|Due\s*Date|Son\s*Ödeme)\s*[:\.]?\s*")
        };
    }

    private static string DetectCurrency(string text)
    {
        if (Regex.IsMatch(text, @"(?:TL|₺|TRY)", RegexOptions.IgnoreCase)) return "TRY";
        if (Regex.IsMatch(text, @"(?:USD|\$)", RegexOptions.IgnoreCase)) return "USD";
        if (Regex.IsMatch(text, @"(?:EUR|€)", RegexOptions.IgnoreCase)) return "EUR";
        if (Regex.IsMatch(text, @"(?:GBP|£)", RegexOptions.IgnoreCase)) return "GBP";
        return "TRY";
    }
}
