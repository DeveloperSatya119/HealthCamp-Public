using System.Globalization;
using System.Reflection;
using System.Text;
using HealthCamp.UI.Models;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace HealthCamp.UI.Services;

public static class Form30PdfGenerator
{
    public static byte[] Generate(EmployeeHealthCheckup record)
    {
        var content = new StringBuilder();
        var checkupDate = record.CheckupDate ?? record.CreatedAt;
        var personExaminedSignature = PdfImage.TryCreate(record.Signature);
        var medicalOfficerSignature = LoadMedicalOfficerSignature();

        Text(content, 255, 808, "[ FORM No. 30 ]", 12, true);
        Text(content, 266, 786, "(RULE 96)", 12, true);
        Text(content, 210, 764, "CERTIFICATE OF FITNESS", 14, true);
        Text(content, 548, 786, "Page 1 of", 7);

        Text(content, 36, 738, $"Employee Code :  {V(record.EmpCode)}", 11);
        Text(content, 229, 738, $"Registration No. :   {RegnNo(record)}", 11);
        Text(content, 409, 738, $"Date :  {checkupDate.ToString("dd-MM-yyyy  hh:mmtt", CultureInfo.InvariantCulture)}", 11);
        Line(content, 30, 728, 588, 728);

        Text(content, 36, 692, "1. Certify That I have personally examined", 11);
        Text(content, 36, 665, "Sri", 11);
        Text(content, 110, 665, V(record.EmployeeName), 11);
        Text(content, 36, 637, "S/O :", 11);
        Text(content, 110, 637, V(record.FatherHusbandName), 11);
        Text(content, 36, 609, "residing at (address)", 11);
        Text(content, 152, 609, V(record.Address), 7);

        Text(content, 36, 581, "who is desirous of being employed as", 11);
        Text(content, 236, 581, V(record.NatureOfJob), 7);
        Text(content, 399, 581, "in", 11);
        Text(content, 415, 581, V(record.FactoryName), 7);
        Text(content, 36, 553, "in", 11);
        Text(content, 59, 553, V(record.Department), 7);
        Text(content, 174, 553, "(Designation) in (Process, department and factory) and that is age, as nearly", 11);
        Text(content, 36, 525, "as can be ascertained from my examination is", 11);
        Text(content, 295, 525, $"{V(record.Age)} Years", 11, true, true);
        Text(content, 356, 525, ", and that he is in my opinion fit/unfit for", 11);
        Text(content, 36, 497, "employment in the above factory as mentioned above.", 11);

        Text(content, 36, 455, "2.  He  may be produced for further examination after a period of", 11);
        Text(content, 420, 455, "One Year", 11, italic: true);

        Text(content, 36, 413, "3. The serial number of previous certificate is", 11);

        if (personExaminedSignature is not null)
        {
            Image(content, "ImPersonSignature", 30, 32, 170, 42);
        }

        if (medicalOfficerSignature is not null)
        {
            Image(content, "ImMedicalOfficerSignature", 372, 32, 180, 42);
        }

        Line(content, 30, 29, 588, 29);
        Text(content, 31, 14, "Signature of Person Examined", 12, true, true);
        Text(content, 378, 14, "Signature of the Medical Officer", 12, true, true);

        return BuildPdf(content.ToString(), personExaminedSignature, medicalOfficerSignature);
    }

    private static byte[] BuildPdf(string content, PdfImage? personExaminedSignature, PdfImage? medicalOfficerSignature)
    {
        var objects = new List<PdfObject>
        {
            PdfObject.Text("<< /Type /Catalog /Pages 2 0 R >>"),
            PdfObject.Text("<< /Type /Pages /Kids [3 0 R] /Count 1 >>")
        };

        var nextObjectId = 7;
        var xObjects = new StringBuilder();
        if (personExaminedSignature is not null)
        {
            xObjects.Append($" /ImPersonSignature {nextObjectId++} 0 R");
        }

        if (medicalOfficerSignature is not null)
        {
            xObjects.Append($" /ImMedicalOfficerSignature {nextObjectId++} 0 R");
        }

        objects.Add(PdfObject.Text($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R /F3 6 0 R >> /XObject <<{xObjects} >> >> /Contents {nextObjectId} 0 R >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Roman >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Bold >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-BoldItalic >>"));

        if (personExaminedSignature is not null)
        {
            objects.Add(PdfObject.Image(personExaminedSignature));
        }

        if (medicalOfficerSignature is not null)
        {
            objects.Add(PdfObject.Image(medicalOfficerSignature));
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

    private static void Image(StringBuilder builder, string name, decimal x, decimal y, decimal width, decimal height)
    {
        builder.Append(CultureInfo.InvariantCulture, $"q {width:0.##} 0 0 {height:0.##} {x:0.##} {y:0.##} cm /{name} Do Q\n");
    }

    private static string Escape(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }

    private static string RegnNo(EmployeeHealthCheckup record)
    {
        return record.RegnNo?.ToString(CultureInfo.InvariantCulture) ?? record.Id.ToString(CultureInfo.InvariantCulture);
    }

    private static string V(object? value)
    {
        return value switch
        {
            null => string.Empty,
            decimal number => number.ToString("0.##", CultureInfo.InvariantCulture),
            int number => number.ToString(CultureInfo.InvariantCulture),
            string text => text.Trim(),
            _ => value.ToString()?.Trim() ?? string.Empty
        };
    }

    private static void WriteAscii(Stream stream, string value)
    {
        stream.Write(Encoding.ASCII.GetBytes(value));
    }

    private static PdfImage? LoadMedicalOfficerSignature()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var resourceStream = assembly.GetManifestResourceStream("HealthCamp.UI.Form31AMedicalOfficerSignature");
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
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "images", "form31a-medical-officer-signature.png"),
            Path.Combine(AppContext.BaseDirectory, "..", "wwwroot", "images", "form31a-medical-officer-signature.png"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "wwwroot", "images", "form31a-medical-officer-signature.png"),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "form31a-medical-officer-signature.png")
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
