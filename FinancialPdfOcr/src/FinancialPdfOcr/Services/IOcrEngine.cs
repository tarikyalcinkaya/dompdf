namespace FinancialPdfOcr.Services;

public interface IOcrEngine : IDisposable
{
    /// <summary>
    /// Bir görüntü byte dizisinden metin çıkarır
    /// </summary>
    (string Text, double Confidence) ExtractText(byte[] imageBytes);

    /// <summary>
    /// Bir görüntü dosyasından metin çıkarır
    /// </summary>
    (string Text, double Confidence) ExtractText(string imagePath);
}
