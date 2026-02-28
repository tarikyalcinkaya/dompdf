namespace FinancialPdfOcr.Extractors;

/// <summary>
/// Finansal belge alanları için Türkçe ve İngilizce regex desenleri
/// </summary>
internal static class RegexPatterns
{
    // --- Para Birimi ---
    public const string Amount = @"[\d.,]+(?:\s*(?:TL|₺|TRY|USD|\$|EUR|€|GBP|£))";
    public const string Decimal = @"[\d]+[.,][\d]{2}";
    public const string MoneyValue = @"(\d{1,3}(?:[.,]\d{3})*(?:[.,]\d{2}))";

    // --- Tarih ---
    public const string DateDMY = @"(\d{1,2})[./\-](\d{1,2})[./\-](\d{2,4})";
    public const string DateYMD = @"(\d{4})[./\-](\d{1,2})[./\-](\d{1,2})";
    public const string DateTurkish = @"(\d{1,2})\s*(Ocak|Şubat|Mart|Nisan|Mayıs|Haziran|Temmuz|Ağustos|Eylül|Ekim|Kasım|Aralık)\s*(\d{4})";

    // --- Vergi ---
    public const string TaxIdTr = @"(?:V\.?K\.?N\.?|VKN|Vergi\s*(?:Kimlik\s*)?(?:No|Numarası))\s*[:\.]?\s*(\d{10,11})";
    public const string TcKimlik = @"(?:T\.?C\.?\s*(?:Kimlik\s*)?(?:No|Numarası))\s*[:\.]?\s*(\d{11})";

    // --- IBAN ---
    public const string IBAN = @"(?:TR\s*\d{2}\s*\d{4}\s*\d{4}\s*\d{4}\s*\d{4}\s*\d{4}\s*\d{2}|[A-Z]{2}\d{2}\s*(?:\w{4}\s*){3,7}\w{1,4})";

    // --- Fatura ---
    public const string InvoiceNumber = @"(?:Fatura\s*(?:No|Numarası|Seri\s*No)|Invoice\s*(?:No|Number|#))\s*[:\.]?\s*([A-Za-z0-9\-/]+)";
    public const string InvoiceDate = @"(?:Fatura\s*Tarihi|Invoice\s*Date|Düzenleme\s*Tarihi)\s*[:\.]?\s*";

    // --- Toplam ---
    public const string GrandTotal = @"(?:Genel\s*Toplam|Grand\s*Total|Toplam\s*Tutar|TOPLAM|Total\s*Amount)\s*[:\.]?\s*";
    public const string SubTotal = @"(?:Ara\s*Toplam|Sub\s*Total|Matrah)\s*[:\.]?\s*";
    public const string TaxTotal = @"(?:KDV\s*(?:Toplam[ıi]?)?|(?:Toplam\s*)?Vergi|(?:Total\s*)?Tax|VAT)\s*[:\.]?\s*";

    // --- Banka ---
    public const string BankAccountNo = @"(?:Hesap\s*(?:No|Numarası)|Account\s*(?:No|Number))\s*[:\.]?\s*(\d[\d\s\-]+)";
    public const string BankBalance = @"(?:Bakiye|Balance)\s*[:\.]?\s*";

    // --- Makbuz ---
    public const string ReceiptNo = @"(?:Fiş\s*No|Makbuz\s*No|Receipt\s*(?:No|Number)|Z\s*No)\s*[:\.]?\s*([A-Za-z0-9\-]+)";
}
