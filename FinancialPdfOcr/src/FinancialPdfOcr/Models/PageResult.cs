namespace FinancialPdfOcr.Models;

public class PageResult
{
    public int PageNumber { get; set; }
    public string Text { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public bool IsImageBased { get; set; }
}
