using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace HealthCamp.UI.Services;

public static class PdfMergeService
{
    public static byte[] Merge(IReadOnlyCollection<byte[]> documents)
    {
        if (documents.Count == 0)
        {
            return Array.Empty<byte>();
        }

        using var output = new PdfDocument();
        foreach (var documentBytes in documents)
        {
            if (documentBytes.Length == 0)
            {
                continue;
            }

            using var inputStream = new MemoryStream(documentBytes);
            using var inputDocument = PdfReader.Open(inputStream, PdfDocumentOpenMode.Import);
            for (var pageIndex = 0; pageIndex < inputDocument.PageCount; pageIndex++)
            {
                output.AddPage(inputDocument.Pages[pageIndex]);
            }
        }

        if (output.PageCount == 0)
        {
            return Array.Empty<byte>();
        }

        using var outputStream = new MemoryStream();
        output.Save(outputStream, false);
        return outputStream.ToArray();
    }
}
