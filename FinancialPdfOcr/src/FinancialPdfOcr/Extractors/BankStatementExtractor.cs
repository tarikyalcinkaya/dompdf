using System.Text.RegularExpressions;
using FinancialPdfOcr.Models;

namespace FinancialPdfOcr.Extractors;

public class BankStatementExtractor : IFinancialDataExtractor
{
    public DocumentType SupportedType => DocumentType.BankStatement;

    private static readonly string[] Keywords =
    {
        "hesap", "account", "ekstre", "statement", "bakiye", "balance",
        "banka", "bank", "iban", "şube", "branch",
        "borç", "debit", "alacak", "credit",
        "açılış bakiyesi", "opening balance", "kapanış bakiyesi", "closing balance",
        "hesap özeti", "account summary", "hareket", "transaction"
    };

    public double CalculateMatchScore(string text)
    {
        var matchCount = ExtractionHelper.CountKeywords(text, Keywords);
        var hasIBAN = Regex.IsMatch(text, RegexPatterns.IBAN, RegexOptions.IgnoreCase);
        var hasAccountNo = Regex.IsMatch(text, RegexPatterns.BankAccountNo, RegexOptions.IgnoreCase);
        var score = (double)matchCount / Keywords.Length;
        if (hasIBAN) score += 0.2;
        if (hasAccountNo) score += 0.1;
        return Math.Min(score, 1.0);
    }

    public object Extract(string text)
    {
        var statement = new BankStatementData
        {
            BankName = ExtractionHelper.FindFirst(text,
                @"(?:Banka\s*(?:Adı)?|Bank\s*(?:Name)?)\s*[:\.]?\s*([^\n\r]+)"),
            BranchName = ExtractionHelper.FindFirst(text,
                @"(?:Şube\s*(?:Adı)?|Branch\s*(?:Name)?)\s*[:\.]?\s*([^\n\r]+)"),
            AccountHolder = ExtractionHelper.FindFirst(text,
                @"(?:Hesap\s*Sahibi|Account\s*(?:Holder|Owner)|Ad[ıi]\s*Soyad[ıi]|Müşteri\s*Ad[ıi])\s*[:\.]?\s*([^\n\r]+)"),
            AccountNumber = ExtractionHelper.FindFirst(text, RegexPatterns.BankAccountNo),
            IBAN = ExtractionHelper.FindIBAN(text),
            Currency = DetectCurrency(text),
            OpeningBalance = ExtractionHelper.FindAmount(text,
                @"(?:Açılış\s*Bakiyesi|Devir\s*Bakiyesi|Opening\s*Balance|Previous\s*Balance)\s*[:\.]?\s*"),
            ClosingBalance = ExtractionHelper.FindAmount(text,
                @"(?:Kapanış\s*Bakiyesi|Güncel\s*Bakiye|Closing\s*Balance|Current\s*Balance)\s*[:\.]?\s*"),
            TotalDebit = ExtractionHelper.FindAmount(text,
                @"(?:Toplam\s*Borç|Total\s*Debit)\s*[:\.]?\s*"),
            TotalCredit = ExtractionHelper.FindAmount(text,
                @"(?:Toplam\s*Alacak|Total\s*Credit)\s*[:\.]?\s*"),
            Transactions = ExtractTransactions(text)
        };

        // Dönem bilgisi
        var periodDates = ExtractPeriod(text);
        statement.StatementPeriodStart = periodDates.Start;
        statement.StatementPeriodEnd = periodDates.End;

        return statement;
    }

    private static List<Transaction> ExtractTransactions(string text)
    {
        var transactions = new List<Transaction>();

        // Tipik banka ekstresi satır formatı: Tarih | Açıklama | Tutar | Bakiye
        var pattern = @"(\d{1,2}[./\-]\d{1,2}[./\-]\d{2,4})\s+(.{5,60}?)\s+(-?[\d.,]+)\s+(-?[\d.,]+)";
        var matches = Regex.Matches(text, pattern, RegexOptions.Multiline);

        foreach (Match match in matches)
        {
            var amount = ExtractionHelper.ParseDecimal(match.Groups[3].Value);
            transactions.Add(new Transaction
            {
                Date = match.Groups[1].Value.Trim(),
                Description = match.Groups[2].Value.Trim(),
                Amount = amount,
                Balance = ExtractionHelper.ParseDecimal(match.Groups[4].Value),
                TransactionType = amount < 0 ? "Borç" : "Alacak"
            });
        }

        return transactions;
    }

    private static (string? Start, string? End) ExtractPeriod(string text)
    {
        // "01.01.2024 - 31.01.2024" formatı
        var match = Regex.Match(text,
            @"(?:Dönem|Period|Tarih\s*Aralığı)\s*[:\.]?\s*" + RegexPatterns.DateDMY + @"\s*[-–]\s*" + RegexPatterns.DateDMY,
            RegexOptions.IgnoreCase);

        if (match.Success)
        {
            var dates = Regex.Matches(match.Value, RegexPatterns.DateDMY);
            if (dates.Count >= 2)
                return (dates[0].Value, dates[1].Value);
        }

        return (null, null);
    }

    private static string DetectCurrency(string text)
    {
        if (Regex.IsMatch(text, @"(?:TL|₺|TRY)", RegexOptions.IgnoreCase)) return "TRY";
        if (Regex.IsMatch(text, @"(?:USD|\$)", RegexOptions.IgnoreCase)) return "USD";
        if (Regex.IsMatch(text, @"(?:EUR|€)", RegexOptions.IgnoreCase)) return "EUR";
        return "TRY";
    }
}
