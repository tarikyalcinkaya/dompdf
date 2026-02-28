namespace FinancialPdfOcr;

public class OcrConfiguration
{
    /// <summary>
    /// Tesseract tessdata dizini yolu.
    /// Varsayılan: ./tessdata
    /// </summary>
    public string TessDataPath { get; set; } = "./tessdata";

    /// <summary>
    /// Tesseract dil(ler)i. Birden fazla dil '+' ile ayrılır.
    /// Örnek: "tur+eng"
    /// </summary>
    public string Language { get; set; } = "tur+eng";
}
