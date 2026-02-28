using FinancialPdfOcr.Models;

namespace FinancialPdfOcr.Services;

public interface IPdfOcrService
{
    /// <summary>
    /// PDF dosyasını OCR ile okur ve yapılandırılmış JSON döner
    /// </summary>
    OcrResult ProcessPdf(byte[] pdfBytes);

    /// <summary>
    /// PDF dosya yolundan okur ve yapılandırılmış JSON döner
    /// </summary>
    OcrResult ProcessPdf(string pdfPath);

    /// <summary>
    /// Stream'den PDF okur ve yapılandırılmış JSON döner
    /// </summary>
    OcrResult ProcessPdf(Stream pdfStream);
}
