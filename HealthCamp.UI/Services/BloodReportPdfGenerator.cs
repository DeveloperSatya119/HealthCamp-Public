using System.Globalization;
using System.Reflection;
using System.Text;
using HealthCamp.UI.Models;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace HealthCamp.UI.Services;

public static class BloodReportPdfGenerator
{
    public static byte[] Generate(EmployeeHealthCheckup record)
    {
        var content = new StringBuilder();
        var checkupDate = record.CheckupDate ?? record.CreatedAt;
        var bloodGroup = ParseBloodGroup(record.BloodGroup);
        var drBankimSignature = LoadSignature(
            "HealthCamp.UI.BloodReportDrBankimSignature",
            "blood-report-dr-bankim-signature.png");
        var checkedBySignature = LoadSignature(
            "HealthCamp.UI.BloodReportCheckedBySignature",
            "blood-report-checked-by-signature.png");

        Text(content, 230, 735, "PATHOLOGY REPORT", 13, true);
        Line(content, 228, 731, 366, 731);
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
        Text(content, 249, 657, "Registration No. :", 12);
        Text(content, 352, 657, record.RegnNo?.ToString(CultureInfo.InvariantCulture) ?? record.Id.ToString(CultureInfo.InvariantCulture), 12);
        Text(content, 397, 657, "Date :", 12);
        Text(content, 436, 657, checkupDate.ToString("dd-MM-yyyy  hh:mmtt", CultureInfo.InvariantCulture), 12);

        Barcode(content, 426, 678, 46, 22, record.RegnNo?.ToString(CultureInfo.InvariantCulture) ?? record.Id.ToString(CultureInfo.InvariantCulture));

        Line(content, 38, 649, 583, 649);
        Text(content, 39, 632, "Test Name", 11, true);
        Text(content, 302, 632, "Result", 11, true);
        Text(content, 402, 632, "Unit", 11, true);
        Text(content, 466, 632, "Normal Value", 11, true);
        Line(content, 38, 622, 583, 622);

        Text(content, 223, 596, "BIOCHEMICAL REPORT", 13, true);
        Line(content, 222, 592, 374, 592);
        Text(content, 39, 574, "RBS", 12);
        Text(content, 303, 574, FormatDecimal(record.RBS), 12);
        Text(content, 402, 574, "mg/dL", 12);
        Text(content, 509, 574, "70-140", 12);

        Text(content, 222, 535, "HEMATOLOGY REPORT", 13, true);
        Line(content, 221, 531, 374, 531);
        Text(content, 39, 514, "Blood Group", 12);
        Text(content, 299, 514, Quote(bloodGroup.Group), 12);
        Text(content, 39, 489, "RH Typing", 12);
        Text(content, 299, 489, bloodGroup.RhTyping, 12);

        Line(content, 39, 111, 583, 111);
        if (checkedBySignature is not null)
        {
            Image(content, "ImCheckedBySignature", 255, 56, 120, 38);
        }
        else
        {
            DrawSignature(content, 313, 84);
        }

        if (drBankimSignature is not null)
        {
            Image(content, "ImDrBankimSignature", 405, 52, 160, 42);
        }
        else
        {
            DrawSignature(content, 484, 82);
        }

        Text(content, 38, 48, "Supplied Sample/Collected in Lab", 11, true);
        Text(content, 272, 48, "Checked By", 11, true);
        Text(content, 389, 48, "Dr. Bankim Behari Mohanty", 11, true);
        Text(content, 38, 30, "Note : This report is not valid for medicolegal purp", 7);
        Text(content, 405, 29, "PAHHOLOGIST(M.D.)", 12, true);

        return BuildPdf(content.ToString(), checkedBySignature, drBankimSignature);
    }

    private static byte[] BuildPdf(string content, PdfImage? checkedBySignature, PdfImage? drBankimSignature)
    {
        var objects = new List<PdfObject>
        {
            PdfObject.Text("<< /Type /Catalog /Pages 2 0 R >>"),
            PdfObject.Text("<< /Type /Pages /Kids [3 0 R] /Count 1 >>")
        };

        var nextObjectId = 6;
        var xObjects = new StringBuilder();
        if (checkedBySignature is not null)
        {
            xObjects.Append($" /ImCheckedBySignature {nextObjectId++} 0 R");
        }

        if (drBankimSignature is not null)
        {
            xObjects.Append($" /ImDrBankimSignature {nextObjectId++} 0 R");
        }

        objects.Add(PdfObject.Text($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> /XObject <<{xObjects} >> >> /Contents {nextObjectId} 0 R >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Roman >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Bold >>"));

        if (checkedBySignature is not null)
        {
            objects.Add(PdfObject.Image(checkedBySignature));
        }

        if (drBankimSignature is not null)
        {
            objects.Add(PdfObject.Image(drBankimSignature));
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

    private static void Text(StringBuilder builder, decimal x, decimal y, string value, int size, bool bold = false)
    {
        builder.Append(CultureInfo.InvariantCulture, $"BT /{(bold ? "F2" : "F1")} {size} Tf {x:0.##} {y:0.##} Td ({Escape(value)}) Tj ET\n");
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

    private static string FormatDecimal(decimal? value)
    {
        return value?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static string Quote(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : $"\"{value}\"";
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

    private static (string Group, string RhTyping) ParseBloodGroup(string? value)
    {
        value = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (value.EndsWith('+'))
        {
            return (value.TrimEnd('+'), "POSITIVE(+VE)");
        }

        if (value.EndsWith('-'))
        {
            return (value.TrimEnd('-'), "NEGATIVE(-VE)");
        }

        return (value, string.Empty);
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
