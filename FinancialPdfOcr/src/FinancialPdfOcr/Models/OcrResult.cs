using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinancialPdfOcr.Models;

public class OcrResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DocumentType DocumentType { get; set; }

    public double OverallConfidence { get; set; }
    public int PageCount { get; set; }
    public string RawText { get; set; } = string.Empty;
    public List<PageResult> Pages { get; set; } = new();

    public InvoiceData? Invoice { get; set; }
    public BankStatementData? BankStatement { get; set; }
    public ReceiptData? Receipt { get; set; }

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    public long ProcessingTimeMs { get; set; }

    public string ToJson(bool indented = true)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = indented,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };
        return JsonSerializer.Serialize(this, options);
    }

    public static OcrResult Failure(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };
}
