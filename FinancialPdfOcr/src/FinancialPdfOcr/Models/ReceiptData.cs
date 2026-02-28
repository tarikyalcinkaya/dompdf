namespace FinancialPdfOcr.Models;

public class ReceiptData
{
    public string? StoreName { get; set; }
    public string? StoreAddress { get; set; }
    public string? TaxId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? Date { get; set; }
    public string? Time { get; set; }
    public string? CashierName { get; set; }
    public List<LineItem> Items { get; set; } = new();
    public decimal? SubTotal { get; set; }
    public decimal? TaxTotal { get; set; }
    public decimal? GrandTotal { get; set; }
    public string? Currency { get; set; }
    public string? PaymentMethod { get; set; }
    public string? CardLastFourDigits { get; set; }
}
