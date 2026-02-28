using FinancialPdfOcr.Extractors;
using FinancialPdfOcr.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinancialPdfOcr.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// FinancialPdfOcr servislerini DI container'a kaydeder.
    /// </summary>
    public static IServiceCollection AddFinancialPdfOcr(
        this IServiceCollection services,
        Action<OcrConfiguration>? configure = null)
    {
        var config = new OcrConfiguration();
        configure?.Invoke(config);

        // OCR Engine (Singleton - Tesseract engine pahalı)
        services.AddSingleton<IOcrEngine>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<TesseractOcrEngine>>();
            return new TesseractOcrEngine(config.TessDataPath, config.Language, logger);
        });

        // PDF Processor
        services.AddScoped<IPdfProcessor, PdfProcessor>();

        // Extractors
        services.AddSingleton<IFinancialDataExtractor, InvoiceExtractor>();
        services.AddSingleton<IFinancialDataExtractor, BankStatementExtractor>();
        services.AddSingleton<IFinancialDataExtractor, ReceiptExtractor>();

        // Classifier
        services.AddScoped<DocumentClassifier>();

        // Ana servis
        services.AddScoped<IPdfOcrService, PdfOcrService>();

        return services;
    }
}
