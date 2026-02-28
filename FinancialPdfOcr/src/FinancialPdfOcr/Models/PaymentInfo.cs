namespace FinancialPdfOcr.Models;

public class PaymentInfo
{
    public string? IBAN { get; set; }
    public string? BankName { get; set; }
    public string? AccountNumber { get; set; }
    public string? PaymentMethod { get; set; }
    public string? DueDate { get; set; }
}
