namespace FinancialPdfOcr.Models;

public class Transaction
{
    public string? Date { get; set; }
    public string? ValueDate { get; set; }
    public string? Description { get; set; }
    public decimal? Amount { get; set; }
    public string? TransactionType { get; set; }
    public decimal? Balance { get; set; }
    public string? ReferenceNumber { get; set; }
}
