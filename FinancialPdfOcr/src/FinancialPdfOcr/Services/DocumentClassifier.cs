using FinancialPdfOcr.Extractors;
using FinancialPdfOcr.Models;
using Microsoft.Extensions.Logging;

namespace FinancialPdfOcr.Services;

public class DocumentClassifier
{
    private readonly IEnumerable<IFinancialDataExtractor> _extractors;
    private readonly ILogger<DocumentClassifier> _logger;

    public DocumentClassifier(IEnumerable<IFinancialDataExtractor> extractors, ILogger<DocumentClassifier> logger)
    {
        _extractors = extractors;
        _logger = logger;
    }

    /// <summary>
    /// Metin içeriğine göre belge tipini belirler
    /// </summary>
    public (DocumentType Type, IFinancialDataExtractor? Extractor) Classify(string text)
    {
        var scores = new List<(DocumentType Type, double Score, IFinancialDataExtractor Extractor)>();

        foreach (var extractor in _extractors)
        {
            var score = extractor.CalculateMatchScore(text);
            scores.Add((extractor.SupportedType, score, extractor));
            _logger.LogDebug("Belge tipi skoru - {Type}: {Score:F3}", extractor.SupportedType, score);
        }

        var best = scores.OrderByDescending(s => s.Score).FirstOrDefault();

        if (best.Score < 0.1)
        {
            _logger.LogWarning("Belge tipi belirlenemedi. En yüksek skor: {Score:F3}", best.Score);
            return (DocumentType.Unknown, null);
        }

        _logger.LogInformation("Belge tipi belirlendi: {Type} (skor: {Score:F3})", best.Type, best.Score);
        return (best.Type, best.Extractor);
    }
}
