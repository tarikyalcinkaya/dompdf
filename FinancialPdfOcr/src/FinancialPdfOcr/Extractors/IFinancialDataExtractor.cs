using FinancialPdfOcr.Models;

namespace FinancialPdfOcr.Extractors;

public interface IFinancialDataExtractor
{
    DocumentType SupportedType { get; }

    /// <summary>
    /// Metnin bu belge tipine ne kadar uygun olduğunu 0-1 arası skorlar
    /// </summary>
    double CalculateMatchScore(string text);

    /// <summary>
    /// Metinden yapılandırılmış veri çıkarır
    /// </summary>
    object Extract(string text);
}
