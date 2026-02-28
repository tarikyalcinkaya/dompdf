using FinancialPdfOcr.Models;

namespace FinancialPdfOcr.Services;

public interface IPdfProcessor
{
    /// <summary>
    /// PDF dosyasından tüm sayfaların metnini çıkarır.
    /// Önce dijital metin denenir, metin yetersizse OCR uygulanır.
    /// </summary>
    List<PageResult> ExtractPages(byte[] pdfBytes);

    /// <summary>
    /// PDF dosya yolundan tüm sayfaların metnini çıkarır
    /// </summary>
    List<PageResult> ExtractPages(string pdfPath);
}
