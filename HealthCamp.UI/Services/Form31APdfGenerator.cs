using System.Globalization;
using System.Reflection;
using System.Text;
using HealthCamp.UI.Models;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace HealthCamp.UI.Services;

public static class Form31APdfGenerator
{
    public static byte[] Generate(EmployeeHealthCheckup record)
    {
        var content = new StringBuilder();
        var checkupDate = record.CheckupDate ?? record.CreatedAt;
        var photo = PdfImage.TryCreate(record.Photo);
        var signature = PdfImage.TryCreate(record.Signature);
        var medicalOfficerSignature = LoadMedicalOfficerSignature();

        DrawFrame(content);
        Text(content, 246, 768, "[ FORM No. 31 - (A) ]", 13, true);
        Text(content, 251, 748, "HEALTH RECORD", 13, true);
        Text(content, 267, 728, "PME / PEME", 12, true);
        Text(content, 214, 706, "Prescribed under RULE 62-I", 12, true);

        if (photo is null)
        {
            Text(content, 501, 738, "PHOTO", 8, true);
            Text(content, 498, 727, "NOT", 8, true);
            Text(content, 493, 716, "AVAILABLE", 8, true);
        }
        else
        {
            Image(content, "ImPhoto", 477, 707, 86, 68);
        }

        Text(content, 566, 706, "Page 1 of 1", 7);
        Text(content, 16, 678, $"Employee Code : {V(record.EmpCode)}", 11);
        Text(content, 229, 678, $"Registration No. :  {RegnNo(record)}", 11);
        Text(content, 415, 678, $"Date : {checkupDate.ToString("dd-MM-yyyy  hh:mmtt", CultureInfo.InvariantCulture)}", 11);

        var leftY = 656m;
        Field(content, 14, ref leftY, "1. Name of the Factory :", V(record.FactoryName));
        Field(content, 14, ref leftY, "2. Name of the Employee :", V(record.EmployeeName));
        Field(content, 14, ref leftY, "3. Employee Distinguishing", V(record.EmployeeDistinguishingNo));
        Text(content, 14, leftY, "No. :", 9);
        leftY -= 14;
        Field(content, 14, ref leftY, "4. Age of the Employee :", $"{V(record.Age)}    YEARS");
        Field(content, 34, ref leftY, "Identification Mark :", V(record.IdentificationMark));
        Field(content, 34, ref leftY, "Nature of Job :", V(record.NatureOfJob));
        Field(content, 14, ref leftY, "5. Date of Employement :", V(record.YearOfEmployment));
        Field(content, 14, ref leftY, "6. Length of Service Year :", V(record.EmploymentYears));
        Text(content, 14, leftY, "7. General Servey :", 9);
        Text(content, 158, leftY, $"R.B.S. :  {V(record.RBS)}", 9);
        Text(content, 249, leftY, $"Hb% :  {V(record.HB)}", 9);
        leftY -= 18;
        Field(content, 34, ref leftY, "Health", V(record.Health));
        Field(content, 34, ref leftY, "Height", $"{V(record.HeightCM)}    Cm");
        Field(content, 34, ref leftY, "Weight", $"{V(record.WeightKG)}    Kg");
        Field(content, 34, ref leftY, "BMI", $"{V(record.BMI)}    Kg/m^2");
        Field(content, 14, ref leftY, "8. Blood Group :", V(record.BloodGroup));
        Field(content, 14, ref leftY, "9. Eye Vision", V(record.EyeVision));
        Field(content, 34, ref leftY, "Use of Glass", V(record.UseOfGlass));
        PairedField(content, ref leftY, "Distance Vision", "RE", V(record.DistanceVisionRE), "LE", V(record.DistanceVisionLE));
        PairedField(content, ref leftY, "Near Vision", "RE", V(record.NearVisionRE), "LE", V(record.NearVisionLE));
        Field(content, 34, ref leftY, "Color Vision", V(record.ColorVision));
        Field(content, 14, ref leftY, "10. Hearing", V(record.Hearing));
        Field(content, 34, ref leftY, "Audiometry", V(record.Audiometry));
        Field(content, 34, ref leftY, "Right Ear", $"{V(record.RightEarDB)}           dB");
        Field(content, 34, ref leftY, "Left Ear", $"{V(record.LeftEarDB)}           dB");
        Field(content, 14, ref leftY, "11. Respiratory System and Chest Measurement", string.Empty);
        Field(content, 34, ref leftY, "Inspiration :", $"{V(record.Inspiration)} Cm");
        Field(content, 34, ref leftY, "Expiration :", $"{V(record.Expiration)} Cm");
        Field(content, 34, ref leftY, "Respirate rate/min :", $"{V(record.RespiratoryRatePerMin)}  /min");
        Field(content, 34, ref leftY, "P.F.T.", V(record.PFT));
        Field(content, 34, ref leftY, "FVC", $"{V(record.FVC)}           %");
        Field(content, 34, ref leftY, "FEV1/FVC", $"{V(record.FEV1FVC)}           %");
        Field(content, 34, ref leftY, "X-RAY", V(record.XRay));
        Field(content, 34, ref leftY, "Remark if any", V(record.RespiratoryRemark));

        var rightY = 656m;
        Text(content, 363, rightY, "12. Cardiovascular system", 9);
        rightY -= 20;
        Field(content, 379, ref rightY, "Pulse :", $"{V(record.PulseRatePerMin)} /min", 525);
        Field(content, 379, ref rightY, "B.P. :", $"{V(record.BPSystolicMMHG)} /       {V(record.BPDiastolicMMHG)} mmHg", 525);
        Field(content, 379, ref rightY, "Heart Sound :", V(record.HeartSound), 525);
        Field(content, 379, ref rightY, "E.C.G. :", V(record.ECG), 525);
        Field(content, 379, ref rightY, "Remark if any", V(record.CardiovascularRemark), 525);
        Field(content, 363, ref rightY, "13. Abdomen", string.Empty, 525);
        Field(content, 379, ref rightY, "Tenderness :", V(record.Tenderness), 525);
        Field(content, 379, ref rightY, "Liver :", V(record.Liver), 525);
        Field(content, 379, ref rightY, "Spleen :", V(record.Spleen), 525);
        Field(content, 363, ref rightY, "14. Nervous System", string.Empty, 525);
        Field(content, 379, ref rightY, "Nervous System :", V(record.NervousSystem), 525);
        Field(content, 379, ref rightY, "History of Fits :", V(record.HistoryOfFits), 525);
        Field(content, 379, ref rightY, "Epilepsy :", V(record.Epilepsy), 525);
        Field(content, 379, ref rightY, "Remark On Mental Health :", V(record.MentalHealthRemark), 525);
        Field(content, 363, ref rightY, "15. Locometer System :", V(record.LocomotorSystem), 526);
        Field(content, 363, ref rightY, "16. Skin Condition :", V(record.SkinCondition), 526);
        Field(content, 363, ref rightY, "17. Hernia :", V(record.Hernia), 526);
        Field(content, 363, ref rightY, "18. Hydrocele :", V(record.Hydrocele), 526);
        Field(content, 363, ref rightY, "19. Present Complain if", V(record.PresentComplaint), 526);
        Field(content, 363, ref rightY, "21. Summary of Findings", string.Empty, 526);
        Field(content, 379, ref rightY, "Heart Disease :", V(record.HeartDisease), 525);
        Field(content, 379, ref rightY, "Hypertension :", V(record.Hypertension), 525);
        Field(content, 379, ref rightY, "Diabetes Mellitus :", V(record.DiabetesMellitus), 525);
        Field(content, 379, ref rightY, "Epilepsy :", V(record.SummaryEpilepsy), 525);
        Field(content, 379, ref rightY, "T.B. :", V(record.TB), 525);
        Field(content, 379, ref rightY, "Others :", V(record.Others), 525);
        Field(content, 379, ref rightY, "Occupational Disease :", V(record.OccupationalDisease), 525);
        Field(content, 363, ref rightY, "22. Recommendation if", V(record.FurtherInvestigationRecommendation), 526);

        if (signature is not null)
        {
            Image(content, "ImSignature", 16, 27, 130, 45);
        }

        if (medicalOfficerSignature is not null)
        {
            Image(content, "ImMedicalOfficerSignature", 408, 27, 210, 45);
        }
        else
        {
            Text(content, 436, 54, "MEDICAL OFFICER", 9, true);
            Text(content, 468, 41, "SIGNATURE", 9, true);
        }

        Text(content, 12, 22, "Signature of the Employee", 12, true, true);
        Text(content, 415, 22, "Signature of the Medical Officer", 12, true, true);

        return BuildPdf(content.ToString(), photo, signature, medicalOfficerSignature);
    }

    private static byte[] BuildPdf(string content, PdfImage? photo, PdfImage? signature, PdfImage? medicalOfficerSignature)
    {
        var objects = new List<PdfObject>
        {
            PdfObject.Text("<< /Type /Catalog /Pages 2 0 R >>"),
            PdfObject.Text("<< /Type /Pages /Kids [3 0 R] /Count 1 >>")
        };

        var nextObjectId = 7;
        var xObjects = new StringBuilder();
        if (photo is not null)
        {
            xObjects.Append($" /ImPhoto {nextObjectId++} 0 R");
        }

        if (signature is not null)
        {
            xObjects.Append($" /ImSignature {nextObjectId++} 0 R");
        }

        if (medicalOfficerSignature is not null)
        {
            xObjects.Append($" /ImMedicalOfficerSignature {nextObjectId++} 0 R");
        }

        objects.Add(PdfObject.Text($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 652 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R /F3 6 0 R >> /XObject <<{xObjects} >> >> /Contents {nextObjectId} 0 R >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Roman >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Bold >>"));
        objects.Add(PdfObject.Text("<< /Type /Font /Subtype /Type1 /BaseFont /Times-BoldItalic >>"));

        if (photo is not null)
        {
            objects.Add(PdfObject.Image(photo));
        }

        if (signature is not null)
        {
            objects.Add(PdfObject.Image(signature));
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

    private static void DrawFrame(StringBuilder builder)
    {
        RectOutline(builder, 12, 84, 628, 745);
        RectOutline(builder, 477, 707, 86, 68);
        Line(builder, 12, 697, 640, 697);
        Line(builder, 12, 670, 640, 670);
        Line(builder, 355, 670, 355, 84);
    }

    private static void Field(StringBuilder builder, decimal x, ref decimal y, string label, string value, decimal valueX = 158)
    {
        Text(builder, x, y, label, 9);
        if (!string.IsNullOrWhiteSpace(value))
        {
            Text(builder, valueX, y, value, 9);
        }

        y -= 16;
    }

    private static void PairedField(StringBuilder builder, ref decimal y, string label, string firstLabel, string firstValue, string secondLabel, string secondValue)
    {
        Text(builder, 34, y, label, 9);
        Text(builder, 158, y, firstLabel, 9);
        Text(builder, 204, y, firstValue, 9);
        Text(builder, 245, y, secondLabel, 9);
        Text(builder, 288, y, secondValue, 9);
        y -= 16;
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

    private static void RectOutline(StringBuilder builder, decimal x, decimal y, decimal width, decimal height)
    {
        builder.Append(CultureInfo.InvariantCulture, $"0.8 w {x:0.##} {y:0.##} {width:0.##} {height:0.##} re S\n");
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
