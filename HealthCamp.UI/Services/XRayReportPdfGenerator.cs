using System.Globalization;
using System.Reflection;
using System.Text;
using HealthCamp.UI.Models;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace HealthCamp.UI.Services;

public static class XRayReportPdfGenerator
{
    public static byte[] Generate(EmployeeHealthCheckup record)
    {
        var content = new StringBuilder();
        var checkupDate = record.CheckupDate ?? record.CreatedAt;
        var registrationNumber = record.RegnNo?.ToString(CultureInfo.InvariantCulture)
                                 ?? record.Id.ToString(CultureInfo.InvariantCulture);
        var radiologistSignature = LoadSignature(
            "HealthCamp.UI.XRayRadiologistSignature",
            "xray-radiologist-signature.png");

        Text(content, 548, 737, "Page 1 0", 7, true);

        Text(content, 39, 710, "Name of the Employee :", 12);
        Text(content, 194, 710, Value(record.EmployeeName), 12);
        Text(content, 39, 685, "Age of the Employee :", 12);
        Text(content, 196, 685, record.Age?.ToString(CultureInfo.InvariantCulture) ?? string.Empty, 12);
        Text(content, 244, 685, "YEARS", 12);
        Text(content, 316, 685, "Sex :", 12);
        Text(content, 349, 685, Value(record.Sex), 12);

        Text(content, 39, 657, "Employee Code :", 12);
        Text(content, 141, 657, Value(record.EmpCode), 12);
        Text(content, 210, 657, "Registration No. :", 12);
        Text(content, 320, 657, registrationNumber, 12);
        Text(content, 397, 657, "Date :", 12);
        Text(content, 436, 657, checkupDate.ToString("dd-MM-yyyy  hh:mmtt", CultureInfo.InvariantCulture), 12);

        Barcode(content, 426, 678, 46, 22, registrationNumber);
        Line(content, 38, 649, 583, 649);

        Text(content, 242, 632, "X-RAY CHEST (PA)", 13, true);
        Line(content, 241, 628, 364, 628);

        Text(content, 63, 607, "* Both lung fields appears clear.No active focal lesion seen.", 12);
        Text(content, 63, 575, "* Bilateral CP angles are free.", 12);
        Text(content, 63, 543, "* Cardiac shadow is within normal limits.", 12);
        Text(content, 63, 511, "* Both hila and mediastinum appears normal.", 12);
        Text(content, 63, 479, "* Both domes of diaphragm are normal in position.", 12);
        Text(content, 63, 447, "* Bony thoracic cage underview appears normal.", 12);

        Text(content, 63, 381, "IMPRESSION:-", 12, true);
        Text(content, 63, 349, "NORMAL STUDY.", 12, italic: true);

        Line(content, 36, 72, 583, 72);
        if (radiologistSignature is not null)
        {
            Image(content, "ImRadiologistSignature", 414, 76, 150, 38);
        }
        else
        {
            DrawSignature(content, 498, 89);
        }

        Text(content, 441, 57, "Radiologist", 11, true);

        return BuildPdf(content.ToString(), radiologistSignature);
    }

    private static byte[] BuildPdf(string content, PdfImage? radiologistSignature)
    {
        var objects = new List<PdfObject>
        {
            PdfObject.Text("<< /Type /Catalog /Pages 2 0 R >>"),
            PdfObject.Text("<< /Type /Pages /Kids [3 0 R] /Count 1 >>")
        };

        var nextObjectId = 7;
        var xObjects = new StringBuilder();
        if (radiologistSignature is not null)
        {
            xObjects.Append($" /ImRadiologistSignature {nextObjectId++} 0 R");
        }

        objects.Add(PdfObject.Text($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R /F3 6 0 R >> /XObject <<{xObjects} >> >> /Contents {nextObjectId} 0 R >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Roman >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Bold >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Italic >>"));

        if (radiologistSignature is not null)
        {
            objects.Add(PdfObject.Image(radiologistSignature));
        }

        objects.Add(PdfObject.Stream(Encoding.ASCII.GetBytes(content)));

        using var stream = new MemoryStream();
        WriteAscii(stream, "%PDF-1.4\n");

        var offsets = new List<long> { 0 };
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(stream.Position);
            WriteAscii(stream, $"{index + 1} 0 obj\n");
            objects[index].WriteTo(stream);
            WriteAscii(stream, "\nendobj\n");
        }

        var xrefOffset = stream.Position;
        WriteAscii(stream, $"xref\n0 {objects.Count + 1}\n");
        WriteAscii(stream, "0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
        {
            WriteAscii(stream, $"{offset:0000000000} 00000 n \n");
        }

        WriteAscii(stream, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");
        return stream.ToArray();
    }

    private static void Text(StringBuilder builder, decimal x, decimal y, string value, int size, bool bold = false, bool italic = false)
    {
        var font = italic ? "F3" : bold ? "F2" : "F1";
        builder.Append(CultureInfo.InvariantCulture, $"BT /{font} {size} Tf {x:0.##} {y:0.##} Td ({Escape(value)}) Tj ET\n");
    }

    private static void Line(StringBuilder builder, decimal x1, decimal y1, decimal x2, decimal y2)
    {
        builder.Append(CultureInfo.InvariantCulture, $"0.8 w {x1:0.##} {y1:0.##} m {x2:0.##} {y2:0.##} l S\n");
    }

    private static void Rect(StringBuilder builder, decimal x, decimal y, decimal width, decimal height)
    {
        builder.Append(CultureInfo.InvariantCulture, $"{x:0.##} {y:0.##} {width:0.##} {height:0.##} re f\n");
    }

    private static void Image(StringBuilder builder, string name, decimal x, decimal y, decimal width, decimal height)
    {
        builder.Append(CultureInfo.InvariantCulture, $"q {width:0.##} 0 0 {height:0.##} {x:0.##} {y:0.##} cm /{name} Do Q\n");
    }

    private static void Barcode(StringBuilder builder, decimal x, decimal y, decimal width, decimal height, string seed)
    {
        var hash = Math.Abs(seed.GetHashCode());
        var cursor = x;
        for (var index = 0; index < 18 && cursor < x + width; index++)
        {
            var barWidth = ((hash >> (index % 12)) & 1) == 0 ? 1 : 2;
            Rect(builder, cursor, y, barWidth, height);
            cursor += barWidth + 1;
        }
    }

    private static void DrawSignature(StringBuilder builder, decimal x, decimal y)
    {
        Line(builder, x - 8, y - 4, x - 2, y + 10);
        Line(builder, x - 2, y + 10, x + 4, y - 10);
        Line(builder, x + 4, y - 10, x + 10, y + 5);
    }

    private static string Escape(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }

    private static string Value(string? value)
    {
        return value?.Trim() ?? string.Empty;
    }

    private static void WriteAscii(Stream stream, string value)
    {
        stream.Write(Encoding.ASCII.GetBytes(value));
    }

    private static PdfImage? LoadSignature(string resourceName, string fileName)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream is not null)
            {
                using var memory = new MemoryStream();
                resourceStream.CopyTo(memory);
                return PdfImage.TryCreate(memory.ToArray());
            }
        }
        catch
        {
            // Fallback to file probing below.
        }

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "images", fileName),
            Path.Combine(AppContext.BaseDirectory, "..", "wwwroot", "images", fileName),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "wwwroot", "images", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", fileName)
        };

        foreach (var path in candidates)
        {
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                return PdfImage.TryCreate(File.ReadAllBytes(path));
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    private sealed record PdfImage(byte[] Data, int Width, int Height)
    {
        public static PdfImage? TryCreate(byte[]? bytes)
        {
            if (bytes is not { Length: > 0 })
            {
                return null;
            }

            try
            {
                using var image = SixLabors.ImageSharp.Image.Load(bytes);
                using var output = new MemoryStream();
                image.Save(output, new JpegEncoder { Quality = 90 });
                return new PdfImage(output.ToArray(), image.Width, image.Height);
            }
            catch
            {
                return null;
            }
        }
    }

    private sealed class PdfObject
    {
        private readonly string dictionary;
        private readonly byte[]? stream;

        private PdfObject(string dictionary, byte[]? stream = null)
        {
            this.dictionary = dictionary;
            this.stream = stream;
        }

        public static PdfObject Text(string value) => new(value);

        public static PdfObject Stream(byte[] bytes) => new($"<< /Length {bytes.Length} >>", bytes);

        public static PdfObject Image(PdfImage image) => new(
            $"<< /Type /XObject /Subtype /Image /Width {image.Width} /Height {image.Height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {image.Data.Length} >>",
            image.Data);

        public void WriteTo(Stream output)
        {
            WriteAscii(output, dictionary);
            if (stream is null)
            {
                return;
            }

            WriteAscii(output, "\nstream\n");
            output.Write(stream);
            WriteAscii(output, "\nendstream");
        }
    }
}
