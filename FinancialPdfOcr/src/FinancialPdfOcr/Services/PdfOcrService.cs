using System.Diagnostics;
using FinancialPdfOcr.Models;
using Microsoft.Extensions.Logging;

namespace FinancialPdfOcr.Services;

public class PdfOcrService : IPdfOcrService
{
    private readonly IPdfProcessor _pdfProcessor;
    private readonly DocumentClassifier _classifier;
    private readonly ILogger<PdfOcrService> _logger;

    public PdfOcrService(
        IPdfProcessor pdfProcessor,
        DocumentClassifier classifier,
        ILogger<PdfOcrService> logger)
    {
        _pdfProcessor = pdfProcessor;
        _classifier = classifier;
        _logger = logger;
    }

    public OcrResult ProcessPdf(string pdfPath)
    {
        if (!File.Exists(pdfPath))
            return OcrResult.Failure($"Dosya bulunamadı: {pdfPath}");

        var pdfBytes = File.ReadAllBytes(pdfPath);
        return ProcessPdf(pdfBytes);
    }

    public OcrResult ProcessPdf(Stream pdfStream)
    {
        using var ms = new MemoryStream();
        pdfStream.CopyTo(ms);
        return ProcessPdf(ms.ToArray());
    }

    public OcrResult ProcessPdf(byte[] pdfBytes)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("PDF işleme başlatıldı. Boyut: {Size} bytes", pdfBytes.Length);

            // 1. PDF sayfalarını çıkar (dijital metin veya OCR)
            var pages = _pdfProcessor.ExtractPages(pdfBytes);

            if (pages.Count == 0)
                return OcrResult.Failure("PDF'den hiçbir sayfa çıkarılamadı");

            // 2. Tüm metin birleştir
            var fullText = string.Join("\n\n--- Sayfa Sonu ---\n\n",
                pages.Select(p => p.Text));

            // 3. Belge tipini sınıflandır
            var (docType, extractor) = _classifier.Classify(fullText);

            // 4. Yapılandırılmış veriyi çıkar
            var result = new OcrResult
            {
                Success = true,
                DocumentType = docType,
                RawText = fullText,
                PageCount = pages.Count,
                Pages = pages,
                OverallConfidence = pages.Average(p => p.Confidence),
                ProcessingTimeMs = sw.ElapsedMilliseconds
            };

            if (extractor != null)
            {
                var extracted = extractor.Extract(fullText);

                switch (docType)
                {
                    case DocumentType.Invoice:
                        result.Invoice = extracted as InvoiceData;
                        break;
                    case DocumentType.BankStatement:
                        result.BankStatement = extracted as BankStatementData;
                        break;
                    case DocumentType.Receipt:
                        result.Receipt = extracted as ReceiptData;
                        break;
                }
            }

            sw.Stop();
            result.ProcessingTimeMs = sw.ElapsedMilliseconds;

            _logger.LogInformation(
                "PDF işleme tamamlandı. Tip: {Type}, Güven: {Confidence:P1}, Süre: {Time}ms",
                docType, result.OverallConfidence, result.ProcessingTimeMs);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PDF işlenirken hata oluştu");
            return OcrResult.Failure($"PDF işlenirken hata: {ex.Message}");
        }
    }
}
