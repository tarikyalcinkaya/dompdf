using Docnet.Core;
using Docnet.Core.Models;
using FinancialPdfOcr.Models;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;

namespace FinancialPdfOcr.Services;

public class PdfProcessor : IPdfProcessor
{
    private readonly IOcrEngine _ocrEngine;
    private readonly ILogger<PdfProcessor> _logger;
    private const int MinTextLengthThreshold = 20;

    public PdfProcessor(IOcrEngine ocrEngine, ILogger<PdfProcessor> logger)
    {
        _ocrEngine = ocrEngine;
        _logger = logger;
    }

    public List<PageResult> ExtractPages(string pdfPath)
    {
        var pdfBytes = File.ReadAllBytes(pdfPath);
        return ExtractPages(pdfBytes);
    }

    public List<PageResult> ExtractPages(byte[] pdfBytes)
    {
        var pages = new List<PageResult>();

        // Önce dijital metin çıkarmayı dene (PdfPig)
        var digitalPages = ExtractDigitalText(pdfBytes);

        // Dijital metin yeterli mi kontrol et
        bool needsOcr = digitalPages.Count == 0 ||
                        digitalPages.All(p => string.IsNullOrWhiteSpace(p.Text) || p.Text.Trim().Length < MinTextLengthThreshold);

        if (!needsOcr)
        {
            _logger.LogInformation("Dijital metin çıkarıldı. Sayfa sayısı: {Count}", digitalPages.Count);
            return digitalPages;
        }

        _logger.LogInformation("Dijital metin yetersiz, OCR uygulanıyor...");
        pages = ExtractWithOcr(pdfBytes);

        return pages;
    }

    private List<PageResult> ExtractDigitalText(byte[] pdfBytes)
    {
        var pages = new List<PageResult>();

        try
        {
            using var document = PdfDocument.Open(pdfBytes);

            foreach (var page in document.GetPages())
            {
                var text = string.Join(" ", page.GetWords().Select(w => w.Text));

                pages.Add(new PageResult
                {
                    PageNumber = page.Number,
                    Text = text,
                    Confidence = string.IsNullOrWhiteSpace(text) ? 0 : 1.0,
                    IsImageBased = false
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PdfPig ile dijital metin çıkarılamadı, OCR'a geçiliyor");
        }

        return pages;
    }

    private List<PageResult> ExtractWithOcr(byte[] pdfBytes)
    {
        var pages = new List<PageResult>();

        try
        {
            using var docReader = DocLib.Instance.GetDocReader(pdfBytes, new PageDimensions(1080, 1920));
            var pageCount = docReader.GetPageCount();

            for (int i = 0; i < pageCount; i++)
            {
                try
                {
                    using var pageReader = docReader.GetPageReader(i);
                    var rawBytes = pageReader.GetImage();
                    var width = pageReader.GetPageWidth();
                    var height = pageReader.GetPageHeight();

                    // BGRA -> BMP formatına dönüştür
                    var bmpBytes = ConvertBgraToBmp(rawBytes, width, height);
                    var (text, confidence) = _ocrEngine.ExtractText(bmpBytes);

                    pages.Add(new PageResult
                    {
                        PageNumber = i + 1,
                        Text = text,
                        Confidence = confidence,
                        IsImageBased = true
                    });

                    _logger.LogDebug("Sayfa {Page}/{Total} OCR tamamlandı. Güven: {Confidence:P1}",
                        i + 1, pageCount, confidence);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Sayfa {Page} OCR yapılırken hata oluştu", i + 1);
                    pages.Add(new PageResult
                    {
                        PageNumber = i + 1,
                        Text = string.Empty,
                        Confidence = 0,
                        IsImageBased = true
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PDF sayfaları görüntüye dönüştürülürken hata oluştu");
        }

        return pages;
    }

    private static byte[] ConvertBgraToBmp(byte[] bgraData, int width, int height)
    {
        int rowSize = ((width * 3 + 3) / 4) * 4;
        int imageSize = rowSize * height;
        int fileSize = 54 + imageSize;

        using var ms = new MemoryStream(fileSize);
        using var writer = new BinaryWriter(ms);

        // BMP Header
        writer.Write((byte)'B');
        writer.Write((byte)'M');
        writer.Write(fileSize);
        writer.Write(0); // reserved
        writer.Write(54); // data offset

        // DIB Header (BITMAPINFOHEADER)
        writer.Write(40); // header size
        writer.Write(width);
        writer.Write(height);
        writer.Write((short)1); // planes
        writer.Write((short)24); // bits per pixel
        writer.Write(0); // compression
        writer.Write(imageSize);
        writer.Write(2835); // x pixels per meter
        writer.Write(2835); // y pixels per meter
        writer.Write(0); // colors used
        writer.Write(0); // important colors

        // Pixel data (bottom-up, BGR)
        for (int y = height - 1; y >= 0; y--)
        {
            for (int x = 0; x < width; x++)
            {
                int srcIndex = (y * width + x) * 4;
                if (srcIndex + 2 < bgraData.Length)
                {
                    writer.Write(bgraData[srcIndex]);     // B
                    writer.Write(bgraData[srcIndex + 1]); // G
                    writer.Write(bgraData[srcIndex + 2]); // R
                }
                else
                {
                    writer.Write((byte)255);
                    writer.Write((byte)255);
                    writer.Write((byte)255);
                }
            }
            // Row padding
            int padding = rowSize - width * 3;
            for (int p = 0; p < padding; p++)
                writer.Write((byte)0);
        }

        return ms.ToArray();
    }
}
