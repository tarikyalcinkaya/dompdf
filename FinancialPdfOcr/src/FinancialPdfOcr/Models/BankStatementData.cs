namespace FinancialPdfOcr.Models;

public class BankStatementData
{
    public string? BankName { get; set; }
    public string? BranchName { get; set; }
    public string? AccountHolder { get; set; }
    public string? AccountNumber { get; set; }
    public string? IBAN { get; set; }
    public string? StatementPeriodStart { get; set; }
    public string? StatementPeriodEnd { get; set; }
    public decimal? OpeningBalance { get; set; }
    public decimal? ClosingBalance { get; set; }
    public string? Currency { get; set; }
    public List<Transaction> Transactions { get; set; } = new();
    public decimal? TotalDebit { get; set; }
    public decimal? TotalCredit { get; set; }
}
