namespace FinancialPdfOcr.Models;

public class InvoiceData
{
    public string? InvoiceNumber { get; set; }
    public string? InvoiceDate { get; set; }
    public string? InvoiceType { get; set; }
    public PartyInfo? Seller { get; set; }
    public PartyInfo? Buyer { get; set; }
    public List<LineItem> LineItems { get; set; } = new();
    public decimal? SubTotal { get; set; }
    public decimal? TaxTotal { get; set; }
    public decimal? GrandTotal { get; set; }
    public string? Currency { get; set; }
    public PaymentInfo? Payment { get; set; }
    public string? Notes { get; set; }
}
