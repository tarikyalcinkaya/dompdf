using Microsoft.Extensions.Logging;
using Tesseract;

namespace FinancialPdfOcr.Services;

public class TesseractOcrEngine : IOcrEngine
{
    private readonly TesseractEngine _engine;
    private readonly ILogger<TesseractOcrEngine> _logger;
    private bool _disposed;

    public TesseractOcrEngine(string tessDataPath, string language, ILogger<TesseractOcrEngine> logger)
    {
        _logger = logger;

        if (!Directory.Exists(tessDataPath))
            throw new DirectoryNotFoundException(
                $"Tesseract veri dizini bulunamadı: {tessDataPath}. " +
                "Tesseract dil dosyalarını (ör. tur.traineddata, eng.traineddata) bu dizine yerleştirin.");

        _engine = new TesseractEngine(tessDataPath, language, EngineMode.Default);
        _engine.SetVariable("tessedit_char_whitelist",
            "ABCÇDEFGĞHIİJKLMNOÖPQRSŞTUÜVWXYZabcçdefgğhıijklmnoöpqrsştuvwxyz0123456789.,;:/-+*%&()[]{}!?@#$^=<>\"' \t\n");

        _logger.LogInformation("Tesseract OCR motoru başlatıldı. Dil: {Language}, Veri dizini: {Path}", language, tessDataPath);
    }

    public (string Text, double Confidence) ExtractText(byte[] imageBytes)
    {
        try
        {
            using var pix = Pix.LoadFromMemory(imageBytes);
            return ProcessImage(pix);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Görüntü byte verisinden OCR yapılırken hata oluştu");
            throw;
        }
    }

    public (string Text, double Confidence) ExtractText(string imagePath)
    {
        try
        {
            using var pix = Pix.LoadFromFile(imagePath);
            return ProcessImage(pix);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Görüntü dosyasından OCR yapılırken hata: {Path}", imagePath);
            throw;
        }
    }

    private (string Text, double Confidence) ProcessImage(Pix pix)
    {
        using var page = _engine.Process(pix);
        var text = page.GetText();
        var confidence = page.GetMeanConfidence();

        _logger.LogDebug("OCR tamamlandı. Güven: {Confidence:P1}, Metin uzunluğu: {Length}",
            confidence, text.Length);

        return (text, confidence);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _engine?.Dispose();
            _disposed = true;
        }
    }
}
