# FinancialPdfOcr

Finansal PDF belgelerinden (fatura, banka ekstresi, makbuz) yapılandırılmış veri çıkaran .NET Core kütüphanesi.

Tesseract OCR motoru kullanarak hem dijital hem de taranmış (görüntü tabanlı) PDF'leri destekler.

## Özellikler

- **Fatura (Invoice)**: Fatura no, tarih, satıcı/alıcı bilgileri, kalem detayları, KDV, toplam tutar, IBAN
- **Banka Ekstresi (Bank Statement)**: Hesap bilgileri, IBAN, dönem, açılış/kapanış bakiyesi, işlem listesi
- **Makbuz/Fiş (Receipt)**: Mağaza adı, kalemler, toplam, ödeme yöntemi, kart bilgisi
- **Otomatik belge tipi tespiti** (sınıflandırma)
- **Türkçe ve İngilizce** dil desteği
- **JSON çıktısı** (yapılandırılmış)
- **Güven skoru** (OCR doğruluk oranı)
- **Sayfa bazlı detay** (her sayfanın metni ve güven skoru)

## Kurulum

### 1. NuGet Paketi

```bash
dotnet add package FinancialPdfOcr
```

### 2. Tesseract Dil Dosyaları

Tesseract'in çalışması için eğitilmiş dil dosyalarına ihtiyacınız var:

```bash
# tessdata dizini oluşturun
mkdir tessdata

# Türkçe ve İngilizce dil dosyalarını indirin
# https://github.com/tesseract-ocr/tessdata adresinden:
# - tur.traineddata (Türkçe)
# - eng.traineddata (İngilizce)
# tessdata/ dizinine yerleştirin
```

## Kullanım

### Temel Kullanım (DI olmadan)

```csharp
using FinancialPdfOcr.Extractors;
using FinancialPdfOcr.Services;
using Microsoft.Extensions.Logging.Abstractions;

// OCR motorunu başlat
var ocrEngine = new TesseractOcrEngine(
    tessDataPath: "./tessdata",
    language: "tur+eng",
    logger: NullLogger<TesseractOcrEngine>.Instance);

// PDF işleyiciyi oluştur
var pdfProcessor = new PdfProcessor(
    ocrEngine,
    NullLogger<PdfProcessor>.Instance);

// Extractors
var extractors = new IFinancialDataExtractor[]
{
    new InvoiceExtractor(),
    new BankStatementExtractor(),
    new ReceiptExtractor()
};

var classifier = new DocumentClassifier(
    extractors,
    NullLogger<DocumentClassifier>.Instance);

// Ana servisi oluştur
var service = new PdfOcrService(
    pdfProcessor,
    classifier,
    NullLogger<PdfOcrService>.Instance);

// PDF'i işle
var result = service.ProcessPdf("fatura.pdf");

// JSON çıktısı al
string json = result.ToJson();
Console.WriteLine(json);
```

### DI ile Kullanım (ASP.NET Core / Generic Host)

```csharp
using FinancialPdfOcr.Extensions;

// Program.cs veya Startup.cs
builder.Services.AddFinancialPdfOcr(config =>
{
    config.TessDataPath = "./tessdata";
    config.Language = "tur+eng";
});

// Controller veya servis içinde
public class MyService
{
    private readonly IPdfOcrService _pdfOcr;

    public MyService(IPdfOcrService pdfOcr)
    {
        _pdfOcr = pdfOcr;
    }

    public string ProcessInvoice(byte[] pdfBytes)
    {
        var result = _pdfOcr.ProcessPdf(pdfBytes);
        return result.ToJson();
    }
}
```

### Stream ile Kullanım

```csharp
using var stream = File.OpenRead("ekstre.pdf");
var result = service.ProcessPdf(stream);
Console.WriteLine(result.ToJson());
```

## Örnek JSON Çıktısı

### Fatura

```json
{
  "success": true,
  "documentType": "Invoice",
  "overallConfidence": 0.92,
  "pageCount": 1,
  "rawText": "FATURA ...",
  "pages": [
    {
      "pageNumber": 1,
      "text": "...",
      "confidence": 0.92,
      "isImageBased": false
    }
  ],
  "invoice": {
    "invoiceNumber": "FAT-2024-001234",
    "invoiceDate": "15.01.2024",
    "invoiceType": "E-Fatura",
    "seller": {
      "name": "ABC Teknoloji A.Ş.",
      "taxId": "1234567890",
      "taxOffice": "Mecidiyeköy"
    },
    "buyer": {
      "name": "XYZ Ltd. Şti.",
      "taxId": "9876543210"
    },
    "lineItems": [
      {
        "rowNumber": 1,
        "description": "Yazılım Lisansı",
        "quantity": 1,
        "unitPrice": 5000.00,
        "totalAmount": 5000.00
      }
    ],
    "subTotal": 5000.00,
    "taxTotal": 900.00,
    "grandTotal": 5900.00,
    "currency": "TRY",
    "payment": {
      "iban": "TR330006100519786457841326",
      "bankName": "Garanti Bankası"
    }
  },
  "processedAt": "2024-01-15T10:30:00Z",
  "processingTimeMs": 1250
}
```

## Proje Yapısı

```
FinancialPdfOcr/
├── FinancialPdfOcr.sln
└── src/FinancialPdfOcr/
    ├── FinancialPdfOcr.csproj
    ├── OcrConfiguration.cs
    ├── Models/
    │   ├── DocumentType.cs
    │   ├── OcrResult.cs
    │   ├── PageResult.cs
    │   ├── InvoiceData.cs
    │   ├── BankStatementData.cs
    │   ├── ReceiptData.cs
    │   ├── LineItem.cs
    │   ├── Transaction.cs
    │   ├── PartyInfo.cs
    │   └── PaymentInfo.cs
    ├── Services/
    │   ├── IPdfOcrService.cs
    │   ├── PdfOcrService.cs
    │   ├── IOcrEngine.cs
    │   ├── TesseractOcrEngine.cs
    │   ├── IPdfProcessor.cs
    │   ├── PdfProcessor.cs
    │   └── DocumentClassifier.cs
    ├── Extractors/
    │   ├── IFinancialDataExtractor.cs
    │   ├── RegexPatterns.cs
    │   ├── ExtractionHelper.cs
    │   ├── InvoiceExtractor.cs
    │   ├── BankStatementExtractor.cs
    │   └── ReceiptExtractor.cs
    └── Extensions/
        └── ServiceCollectionExtensions.cs
```

## Bağımlılıklar

| Paket | Amaç |
|-------|-------|
| `Tesseract` (5.2.0) | Tesseract OCR .NET wrapper |
| `UglyToad.PdfPig` (0.1.9) | Dijital PDF metin çıkarma |
| `Docnet.Core` (2.6.0) | PDF sayfalarını görüntüye dönüştürme |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | DI desteği |
| `Microsoft.Extensions.Logging.Abstractions` | Logging desteği |

## Gereksinimler

- .NET 8.0+
- Tesseract OCR dil dosyaları (`tessdata/` dizininde)
  - `tur.traineddata` - Türkçe
  - `eng.traineddata` - İngilizce

## Lisans

MIT
