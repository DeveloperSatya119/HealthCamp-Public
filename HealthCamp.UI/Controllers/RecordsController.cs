using System.Security.Claims;
using System.Data;
using System.Data.Common;
using System.Globalization;
using HealthCamp.UI.Data;
using HealthCamp.UI.Models;
using HealthCamp.UI.Services;
using HealthCamp.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Controllers;

[Authorize(Policy = "RecordsRead")]
public class RecordsController(
    HealthCampDbContext context,
    IApplicationLogService applicationLogService) : Controller
{
    private static readonly HashSet<string> AllowedImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    public async Task<IActionResult> Index(string? searchText)
    {
        searchText = searchText?.Trim();

        var query = context.EmployeeHealthCheckups.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            if (DateTime.TryParse(searchText, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                query = query.Where(record =>
                    (record.EmployeeName != null && record.EmployeeName.Contains(searchText))
                    || (record.Mobile != null && record.Mobile.Contains(searchText))
                    || ((record.CheckupDate ?? record.CreatedAt) >= date.Date
                        && (record.CheckupDate ?? record.CreatedAt) < date.Date.AddDays(1)));
            }
            else
            {
                query = query.Where(record =>
                    (record.EmployeeName != null && record.EmployeeName.Contains(searchText))
                    || (record.Mobile != null && record.Mobile.Contains(searchText)));
            }
        }

        var records = await query
            .OrderByDescending(record => record.CreatedAt)
            .ToListAsync();

        ViewBag.SearchText = searchText;

        return View(records);
    }

    [Authorize(Policy = "RecordsWrite")]
    public async Task<IActionResult> SearchEmployeeMaster(string? term, int page = 1, int pageSize = 10)
    {
        term = term?.Trim();
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 5, 50);

        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;
        if (shouldClose)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var countCommand = connection.CreateCommand();
            countCommand.CommandText = """
                SELECT COUNT(1)
                FROM dbo.EmployeeMaster
                WHERE @term IS NULL OR EMP_NAME LIKE @term;
                """;
            var countParameter = countCommand.CreateParameter();
            countParameter.ParameterName = "@term";
            countParameter.Value = string.IsNullOrWhiteSpace(term) ? DBNull.Value : $"%{term}%";
            countCommand.Parameters.Add(countParameter);
            var total = Convert.ToInt32(await countCommand.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT
                    REGN_CMP,
                    EMP_CONTRACTOR,
                    EMP_AADHAR,
                    EMP_NAME,
                    EMP_SEX,
                    EMP_MOBILE,
                    EMP_FH,
                    EMP_AT,
                    EMP_PO,
                    EMP_PS,
                    EMP_DIST,
                    EMP_STATE,
                    EMP_DIST_NO,
                    EMP_DOB,
                    EMP_AGE,
                    EMP_ID_MARK,
                    EMP_JOB_NATURE,
                    EMP_DEPT,
                    EMP_YEAR,
                    EMP_YEAR_NOS,
                    EMP_HEALTH,
                    EMP_HEIGHT,
                    EMP_WEIGHT,
                    EMP_BMI,
                    EMP_RBS,
                    EMP_BLDG,
                    EMP_HB
                FROM dbo.EmployeeMaster
                WHERE @term IS NULL OR EMP_NAME LIKE @term
                ORDER BY EMP_NAME
                OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;
                """;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@term";
            parameter.Value = string.IsNullOrWhiteSpace(term) ? DBNull.Value : $"%{term}%";
            command.Parameters.Add(parameter);
            var offsetParameter = command.CreateParameter();
            offsetParameter.ParameterName = "@offset";
            offsetParameter.Value = (page - 1) * pageSize;
            command.Parameters.Add(offsetParameter);
            var pageSizeParameter = command.CreateParameter();
            pageSizeParameter.ParameterName = "@pageSize";
            pageSizeParameter.Value = pageSize;
            command.Parameters.Add(pageSizeParameter);

            var results = new List<object>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var addressParts = new[]
                {
                    ReadString(reader, "EMP_AT"),
                    ReadString(reader, "EMP_PO"),
                    ReadString(reader, "EMP_PS"),
                    ReadString(reader, "EMP_DIST"),
                    ReadString(reader, "EMP_STATE")
                }.Where(value => !string.IsNullOrWhiteSpace(value) && value != "-");

                results.Add(new
                {
                    ecd = ReadString(reader, "REGN_CMP"),
                    factoryName = ReadString(reader, "REGN_CMP"),
                    contractorName = ReadString(reader, "EMP_CONTRACTOR"),
                    aadhar = ReadString(reader, "EMP_AADHAR"),
                    patientName = ReadString(reader, "EMP_NAME"),
                    gender = ReadString(reader, "EMP_SEX"),
                    phoneNumber = ReadString(reader, "EMP_MOBILE"),
                    fatherOrHusbandName = ReadString(reader, "EMP_FH"),
                    address = string.Join(", ", addressParts),
                    employeeDistinguishingNo = ReadString(reader, "EMP_DIST_NO"),
                    dateOfBirth = DateOnlyString(ReadString(reader, "EMP_DOB")),
                    age = ReadString(reader, "EMP_AGE"),
                    identificationMark = ReadString(reader, "EMP_ID_MARK"),
                    natureOfJob = ReadString(reader, "EMP_JOB_NATURE"),
                    department = ReadString(reader, "EMP_DEPT"),
                    yearOfEmployment = ReadString(reader, "EMP_YEAR"),
                    yearsOfEmployment = ReadString(reader, "EMP_YEAR_NOS"),
                    health = ReadString(reader, "EMP_HEALTH"),
                    heightCm = ReadString(reader, "EMP_HEIGHT"),
                    weightKg = ReadString(reader, "EMP_WEIGHT"),
                    bmi = ReadString(reader, "EMP_BMI"),
                    rbs = ReadString(reader, "EMP_RBS"),
                    bloodGroup = ReadString(reader, "EMP_BLDG"),
                    hb = ReadString(reader, "EMP_HB")
                });
            }

            return Json(new { items = results, total, page, pageSize });
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    [Authorize(Policy = "RecordsWrite")]
    public async Task<IActionResult> SearchSimpleMaster(string type, string? term, int page = 1, int pageSize = 10)
    {
        term = term?.Trim();
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 5, 50);
        if (!TryGetSimpleMaster(type, out var tableName, out var columnName))
        {
            return Json(new { items = Array.Empty<string>(), total = 0, page, pageSize });
        }

        var values = new List<string>();
        var total = 0;
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;
        if (shouldClose)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var countCommand = connection.CreateCommand();
            countCommand.CommandText = $"""
                SELECT COUNT(1)
                FROM (
                    SELECT DISTINCT [{columnName}]
                    FROM dbo.[{tableName}]
                    WHERE [{columnName}] IS NOT NULL
                      AND LTRIM(RTRIM([{columnName}])) <> ''
                      AND (@term IS NULL OR [{columnName}] LIKE @term)
                ) AS ValuesToCount;
                """;
            var countParameter = countCommand.CreateParameter();
            countParameter.ParameterName = "@term";
            countParameter.Value = string.IsNullOrWhiteSpace(term) ? DBNull.Value : $"%{term}%";
            countCommand.Parameters.Add(countParameter);
            total = Convert.ToInt32(await countCommand.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

            await using var command = connection.CreateCommand();
            command.CommandText = $"""
                SELECT DISTINCT [{columnName}]
                FROM dbo.[{tableName}]
                WHERE [{columnName}] IS NOT NULL
                  AND LTRIM(RTRIM([{columnName}])) <> ''
                  AND (@term IS NULL OR [{columnName}] LIKE @term)
                ORDER BY [{columnName}]
                OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;
                """;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@term";
            parameter.Value = string.IsNullOrWhiteSpace(term) ? DBNull.Value : $"%{term}%";
            command.Parameters.Add(parameter);
            var offsetParameter = command.CreateParameter();
            offsetParameter.ParameterName = "@offset";
            offsetParameter.Value = (page - 1) * pageSize;
            command.Parameters.Add(offsetParameter);
            var pageSizeParameter = command.CreateParameter();
            pageSizeParameter.ParameterName = "@pageSize";
            pageSizeParameter.Value = pageSize;
            command.Parameters.Add(pageSizeParameter);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var value = reader.GetValue(0)?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    values.Add(value);
                }
            }
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }

        return Json(new { items = values, total, page, pageSize });
    }

    [Authorize(Policy = "RecordsWrite")]
    public async Task<IActionResult> Create(long? savedRecordId = null)
    {
        return View(new HealthRecordFormViewModel
        {
            SavedRecordId = savedRecordId,
            NextRegnNo = await NextRegistrationNumberAsync()
        });
    }

    [HttpPost]
    [Authorize(Policy = "RecordsWrite")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HealthRecordFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await applicationLogService.LogAsync(
                "CreatePatientRecordValidationFailed",
                $"Create patient record request failed validation. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
                "Warning");
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                return BadRequest(new { message = "Please fix the highlighted patient record errors." });
            }

            TempData["ToastError"] = "Please fix the highlighted patient record errors.";
            return View(model);
        }

        var photo = await ReadImageAsync(model.PhotoUpload, model.CapturedPhotoDataUrl, nameof(model.PhotoUpload));
        var signature = await ReadImageAsync(model.SignatureUpload, null, nameof(model.SignatureUpload));
        if (!ModelState.IsValid)
        {
            await applicationLogService.LogAsync(
                "CreatePatientRecordImageValidationFailed",
                $"Create patient record request failed image validation. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
                "Warning");
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                return BadRequest(new { message = "Please upload valid image files." });
            }

            TempData["ToastError"] = "Please upload valid image files.";
            return View(model);
        }

        var form = Request.Form;
        await EnsureSimpleMasterValueAsync("contractor", Text(form, "ContractorName"));
        await EnsureSimpleMasterValueAsync("idMark", Text(form, "IdentificationMark"));
        await EnsureSimpleMasterValueAsync("jobNature", Text(form, "NatureOfJob"));
        await EnsureSimpleMasterValueAsync("department", Text(form, "Department"));

        var nextRegnNo = await NextRegistrationNumberAsync();
        var currentUserId = CurrentUserId();
        var currentUserName = User.Identity?.Name;
        var nowUtc = DateTime.UtcNow;

        var checkup = new EmployeeHealthCheckup
        {
            RegnNo = nextRegnNo,
            CheckupDate = DateTime.Now,
            EmployeeName = model.PatientName.Trim(),
            EmployeeDistinguishingNo = Text(form, "EmployeeDistinguishingNo"),
            EmpCode = string.IsNullOrWhiteSpace(model.Ecd) ? null : model.Ecd.Trim(),
            AadhaarNo = Text(form, "Aadhar"),
            FactoryName = "IFFCO",
            ContractorName = Text(form, "ContractorName"),
            Sex = model.Gender.Trim(),
            Mobile = model.PhoneNumber.Trim(),
            FatherHusbandName = Text(form, "FatherOrHusbandName"),
            Address = Text(form, "Address"),
            DateOfBirth = DateOnlyValue(form, "DateOfBirth"),
            Age = model.Age,
            IdentificationMark = Text(form, "IdentificationMark"),
            NatureOfJob = Text(form, "NatureOfJob"),
            Department = Text(form, "Department"),
            YearOfEmployment = IntValue(form, "YearOfEmployment"),
            EmploymentYears = IntValue(form, "YearsOfEmployment"),
            Health = Text(form, "Health"),
            HeightCM = model.HeightCm,
            WeightKG = model.WeightKg,
            BMI = DecimalValue(form, "Bmi"),
            BloodGroup = Text(form, "BloodGroup"),
            RBS = DecimalValue(form, "Rbs"),
            HB = DecimalValue(form, "Hb"),
            EyeVision = Text(form, "EyeVision"),
            UseOfGlass = Text(form, "UseOfGlass"),
            DistanceVisionRE = Text(form, "DistanceVisionRe"),
            DistanceVisionLE = Text(form, "DistanceVisionLe"),
            NearVisionRE = Text(form, "NearVisionRe"),
            NearVisionLE = Text(form, "NearVisionLe"),
            ColorVision = Text(form, "ColorVision"),
            Hearing = Text(form, "Hearing"),
            Audiometry = Text(form, "Audiometry"),
            RightEarDB = Text(form, "RightEarDb"),
            LeftEarDB = Text(form, "LeftEarDb"),
            Inspiration = DecimalValue(form, "Inspiration"),
            Expiration = DecimalValue(form, "Expiration"),
            RespiratoryRatePerMin = IntValue(form, "RespiratoryRate"),
            PFT = Text(form, "Pft"),
            FVC = Text(form, "Fvc"),
            FEV1FVC = Text(form, "Fev1Fvc"),
            XRay = Text(form, "XRay"),
            RespiratoryRemark = Text(form, "RespiratoryRemark"),
            PulseRatePerMin = IntValue(form, "PulseRate"),
            BPSystolicMMHG = IntValue(model.BloodPressure),
            BPDiastolicMMHG = IntValue(form, "BPDiastolicMMHG"),
            HeartSound = Text(form, "HeartSound"),
            ECG = Text(form, "Ecg"),
            CardiovascularRemark = Text(form, "CardiovascularRemark"),
            Tenderness = Text(form, "Tenderness"),
            Liver = Text(form, "Liver"),
            Spleen = Text(form, "Spleen"),
            NervousSystem = Text(form, "NervousSystem"),
            HistoryOfFits = Text(form, "HistoryOfFits"),
            Epilepsy = Text(form, "Epilepsy"),
            MentalHealthRemark = Text(form, "MentalHealthRemark"),
            LocomotorSystem = Text(form, "LocomoterSystem"),
            SkinCondition = Text(form, "SkinCondition"),
            Hernia = Text(form, "Hernia"),
            Hydrocele = Text(form, "Hydrocele"),
            PresentComplaint = Text(form, "PresentComplaint"),
            HeartDisease = Text(form, "HeartDisease"),
            Hypertension = Text(form, "Hypertension"),
            DiabetesMellitus = Text(form, "DiabetesMellitus"),
            SummaryEpilepsy = Text(form, "SummaryEpilepsy"),
            TB = Text(form, "Tb"),
            Others = Text(form, "Others"),
            OccupationalDisease = Text(form, "OccupationalDisease"),
            FurtherInvestigationRecommendation = model.Notes.Trim(),
            Photo = photo.Content,
            PhotoContentType = photo.ContentType,
            Signature = signature.Content,
            SignatureContentType = signature.ContentType,
            CreatedAt = nowUtc,
            CreatedDate = nowUtc,
            CreatedByUserId = currentUserId,
            CreatedByName = currentUserName
        };

        NormalizeEmployeeText(checkup);
        context.EmployeeHealthCheckups.Add(checkup);

        await context.SaveChangesAsync();
        await applicationLogService.LogAsync(
            "PatientRecordCreated",
            $"Patient record created successfully. RecordId: {checkup.Id}. Request: {RequestLogPayloadBuilder.Build(HttpContext)}",
            "Information");
        TempData["ToastSuccess"] = "Patient record created successfully.";

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return Json(new
            {
                id = checkup.Id,
                regnNo = checkup.RegnNo,
                message = "Patient record created successfully."
            });
        }

        return RedirectToAction(nameof(Create), new { savedRecordId = checkup.Id });
    }

    [Authorize(Policy = "RecordsWrite")]
    public async Task<IActionResult> Edit(long id)
    {
        return await context.EmployeeHealthCheckups.AnyAsync(record => record.Id == id)
            ? RedirectToAction(nameof(Index))
            : NotFound();
    }

    public async Task<IActionResult> BloodReport(long? id)
    {
        var record = await FindReportRecordAsync(id);

        var pdf = BloodReportPdfGenerator.Generate(record);
        var fileName = BuildReportFileName(record, "Blood");
        return File(pdf, "application/pdf", fileName);
    }

    public async Task<IActionResult> XRayReport(long? id)
    {
        var record = await FindReportRecordAsync(id);

        var pdf = XRayReportPdfGenerator.Generate(record);
        var fileName = BuildReportFileName(record, "X-Ray");
        return File(pdf, "application/pdf", fileName);
    }

    public async Task<IActionResult> Form31A(long? id)
    {
        var record = await FindReportRecordAsync(id);

        var pdf = Form31APdfGenerator.Generate(record);
        var fileName = BuildReportFileName(record, "Form31A");
        return File(pdf, "application/pdf", fileName);
    }

    public async Task<IActionResult> Form30(long? id)
    {
        var record = await FindReportRecordAsync(id);

        var pdf = Form30PdfGenerator.Generate(record);
        var fileName = BuildReportFileName(record, "Form30");
        return File(pdf, "application/pdf", fileName);
    }

    [HttpPost]
    [Authorize(Policy = "RecordsWrite")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, EmployeeHealthCheckup model, IFormFile? photoUpload, IFormFile? signatureUpload, string? capturedPhotoDataUrl)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var record = await context.EmployeeHealthCheckups.FindAsync(id);
        if (record is null)
        {
            return NotFound();
        }

        var photo = await ReadImageAsync(photoUpload, capturedPhotoDataUrl, nameof(photoUpload));
        var signature = await ReadImageAsync(signatureUpload, null, nameof(signatureUpload));
        if (!ModelState.IsValid)
        {
            TempData["ToastError"] = "Please upload valid image files.";
            return RedirectToAction(nameof(Index));
        }

        var existingPhoto = record.Photo;
        var existingPhotoContentType = record.PhotoContentType;
        var existingSignature = record.Signature;
        var existingSignatureContentType = record.SignatureContentType;
        var createdAt = record.CreatedAt;
        var createdDate = record.CreatedDate;
        var createdByUserId = record.CreatedByUserId;
        var createdByName = record.CreatedByName;

        await EnsureSimpleMasterValueAsync("contractor", model.ContractorName);
        await EnsureSimpleMasterValueAsync("idMark", model.IdentificationMark);
        await EnsureSimpleMasterValueAsync("jobNature", model.NatureOfJob);
        await EnsureSimpleMasterValueAsync("department", model.Department);

        context.Entry(record).CurrentValues.SetValues(model);
        record.CreatedAt = createdAt;
        record.CreatedDate = createdDate;
        record.CreatedByUserId = createdByUserId;
        record.CreatedByName = createdByName;
        record.UpdatedDate = DateTime.UtcNow;
        record.UpdatedByUserId = CurrentUserId();
        record.UpdatedByName = User.Identity?.Name;

        if (photo.Content is not null)
        {
            record.Photo = photo.Content;
            record.PhotoContentType = photo.ContentType;
        }
        else
        {
            record.Photo = existingPhoto;
            record.PhotoContentType = existingPhotoContentType;
        }

        if (signature.Content is not null)
        {
            record.Signature = signature.Content;
            record.SignatureContentType = signature.ContentType;
        }
        else
        {
            record.Signature = existingSignature;
            record.SignatureContentType = existingSignatureContentType;
        }

        NormalizeEmployeeText(record);
        await context.SaveChangesAsync();
        TempData["ToastSuccess"] = "Patient record updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "RecordsWrite")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id)
    {
        var record = await context.EmployeeHealthCheckups.FindAsync(id);
        if (record is not null)
        {
            context.EmployeeHealthCheckups.Remove(record);
            await context.SaveChangesAsync();
            TempData["ToastSuccess"] = "Patient record deleted successfully.";
        }
        else
        {
            TempData["ToastWarning"] = "Patient record was not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<(byte[]? Content, string? ContentType)> ReadImageAsync(IFormFile? upload, string? dataUrl, string fieldName)
    {
        if (upload is { Length: > 0 })
        {
            if (!AllowedImageTypes.Contains(upload.ContentType))
            {
                ModelState.AddModelError(fieldName, "Upload a JPG, PNG or WebP image.");
                return (null, null);
            }

            await using var stream = upload.OpenReadStream();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            return (memory.ToArray(), upload.ContentType);
        }

        if (string.IsNullOrWhiteSpace(dataUrl))
        {
            return (null, null);
        }

        var commaIndex = dataUrl.IndexOf(',');
        if (!dataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) || commaIndex < 0)
        {
            ModelState.AddModelError(fieldName, "Captured photo is not a valid image.");
            return (null, null);
        }

        var metadata = dataUrl[..commaIndex];
        var contentType = metadata[5..].Split(';')[0];
        if (!AllowedImageTypes.Contains(contentType))
        {
            ModelState.AddModelError(fieldName, "Captured photo must be JPG, PNG or WebP.");
            return (null, null);
        }

        try
        {
            return (Convert.FromBase64String(dataUrl[(commaIndex + 1)..]), contentType);
        }
        catch (FormatException)
        {
            ModelState.AddModelError(fieldName, "Captured photo is not a valid image.");
            return (null, null);
        }
    }

    private static string? Text(IFormCollection form, string key)
    {
        var value = form[key].ToString().Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static int? IntValue(IFormCollection form, string key)
    {
        return IntValue(form[key].ToString());
    }

    private static int? IntValue(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    private static decimal? DecimalValue(IFormCollection form, string key)
    {
        return decimal.TryParse(form[key].ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    private static DateOnly? DateOnlyValue(IFormCollection form, string key)
    {
        return DateOnly.TryParse(form[key].ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : null;
    }

    private static string? ReadString(DbDataReader reader, string columnName)
    {
        var value = reader[columnName];
        var text = value == DBNull.Value ? null : value.ToString()?.Trim();
        return string.IsNullOrWhiteSpace(text) || text == "-" ? null : text;
    }

    private static string? DateOnlyString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : value;
    }

    private async Task EnsureSimpleMasterValueAsync(string type, string? value)
    {
        value = NormalizeText(value);
        if (string.IsNullOrWhiteSpace(value) || !TryGetSimpleMaster(type, out var tableName, out var columnName))
        {
            return;
        }

        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State == ConnectionState.Closed;
        if (shouldClose)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"""
                IF NOT EXISTS (
                    SELECT 1
                    FROM dbo.[{tableName}]
                    WHERE UPPER(LTRIM(RTRIM([{columnName}]))) = UPPER(LTRIM(RTRIM(@value)))
                )
                BEGIN
                    INSERT INTO dbo.[{tableName}] ([{columnName}])
                    VALUES (@value);
                END;
                """;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@value";
            parameter.Value = value;
            command.Parameters.Add(parameter);
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static bool TryGetSimpleMaster(string type, out string tableName, out string columnName)
    {
        (tableName, columnName) = type switch
        {
            "contractor" => ("EmployeeContractorMaster", "EMP_CONTRACTOR"),
            "idMark" => ("EmployeeIdMarkMaster", "EMP_ID_MARK"),
            "jobNature" => ("EmployeeJobNatureMaster", "EMP_JOB_NATURE"),
            "department" => ("EmployeeDeptMaster", "EMP_DEPT"),
            _ => (string.Empty, string.Empty)
        };

        return !string.IsNullOrWhiteSpace(tableName);
    }

    private static void NormalizeEmployeeText(EmployeeHealthCheckup checkup)
    {
        checkup.EmployeeName = NormalizeText(checkup.EmployeeName) ?? string.Empty;
        checkup.EmployeeDistinguishingNo = NormalizeText(checkup.EmployeeDistinguishingNo);
        checkup.EmpCode = NormalizeText(checkup.EmpCode);
        checkup.AadhaarNo = NormalizeText(checkup.AadhaarNo);
        checkup.FactoryName = "IFFCO";
        checkup.ContractorName = NormalizeText(checkup.ContractorName);
        checkup.Sex = NormalizeText(checkup.Sex);
        checkup.Mobile = NormalizeText(checkup.Mobile);
        checkup.FatherHusbandName = NormalizeText(checkup.FatherHusbandName);
        checkup.Address = NormalizeText(checkup.Address);
        checkup.IdentificationMark = NormalizeText(checkup.IdentificationMark);
        checkup.NatureOfJob = NormalizeText(checkup.NatureOfJob);
        checkup.Department = NormalizeText(checkup.Department);
        checkup.Health = NormalizeText(checkup.Health);
        checkup.BloodGroup = NormalizeText(checkup.BloodGroup);
        checkup.EyeVision = NormalizeText(checkup.EyeVision);
        checkup.UseOfGlass = NormalizeText(checkup.UseOfGlass);
        checkup.DistanceVisionRE = NormalizeText(checkup.DistanceVisionRE);
        checkup.DistanceVisionLE = NormalizeText(checkup.DistanceVisionLE);
        checkup.NearVisionRE = NormalizeText(checkup.NearVisionRE);
        checkup.NearVisionLE = NormalizeText(checkup.NearVisionLE);
        checkup.ColorVision = NormalizeText(checkup.ColorVision);
        checkup.Hearing = NormalizeText(checkup.Hearing);
        checkup.Audiometry = NormalizeText(checkup.Audiometry);
        checkup.RightEarDB = NormalizeText(checkup.RightEarDB);
        checkup.LeftEarDB = NormalizeText(checkup.LeftEarDB);
        checkup.PFT = NormalizeText(checkup.PFT);
        checkup.FVC = NormalizeText(checkup.FVC);
        checkup.FEV1FVC = NormalizeText(checkup.FEV1FVC);
        checkup.XRay = NormalizeText(checkup.XRay);
        checkup.RespiratoryRemark = NormalizeText(checkup.RespiratoryRemark);
        checkup.HeartSound = NormalizeText(checkup.HeartSound);
        checkup.ECG = NormalizeText(checkup.ECG);
        checkup.CardiovascularRemark = NormalizeText(checkup.CardiovascularRemark);
        checkup.Tenderness = NormalizeText(checkup.Tenderness);
        checkup.Liver = NormalizeText(checkup.Liver);
        checkup.Spleen = NormalizeText(checkup.Spleen);
        checkup.NervousSystem = NormalizeText(checkup.NervousSystem);
        checkup.HistoryOfFits = NormalizeText(checkup.HistoryOfFits);
        checkup.Epilepsy = NormalizeText(checkup.Epilepsy);
        checkup.MentalHealthRemark = NormalizeText(checkup.MentalHealthRemark);
        checkup.LocomotorSystem = NormalizeText(checkup.LocomotorSystem);
        checkup.SkinCondition = NormalizeText(checkup.SkinCondition);
        checkup.Hernia = NormalizeText(checkup.Hernia);
        checkup.Hydrocele = NormalizeText(checkup.Hydrocele);
        checkup.PresentComplaint = NormalizeText(checkup.PresentComplaint);
        checkup.HeartDisease = NormalizeText(checkup.HeartDisease);
        checkup.Hypertension = NormalizeText(checkup.Hypertension);
        checkup.DiabetesMellitus = NormalizeText(checkup.DiabetesMellitus);
        checkup.SummaryEpilepsy = NormalizeText(checkup.SummaryEpilepsy);
        checkup.TB = NormalizeText(checkup.TB);
        checkup.Others = NormalizeText(checkup.Others);
        checkup.OccupationalDisease = NormalizeText(checkup.OccupationalDisease);
        checkup.FurtherInvestigationRecommendation = NormalizeText(checkup.FurtherInvestigationRecommendation);
    }

    private static string? NormalizeText(string? value)
    {
        value = value?.Trim();
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.ToUpperInvariant();
    }

    private int? CurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;
    }

    private static string BuildReportFileName(EmployeeHealthCheckup record, string reportName)
    {
        var name = string.IsNullOrWhiteSpace(record.EmployeeName)
            ? "Patient"
            : record.EmployeeName.Trim();
        var safeName = string.Join("_", name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries))
            .Replace(' ', '_');
        var reportDate = (record.CheckupDate ?? record.CreatedAt).ToString("ddMMyyHHmm", CultureInfo.InvariantCulture);

        return $"{safeName}_{reportDate}_{reportName}.pdf";
    }

    private async Task<EmployeeHealthCheckup> FindReportRecordAsync(long? id)
    {
        if (id is not > 0)
        {
            return BlankReportRecord();
        }

        return await context.EmployeeHealthCheckups
                   .AsNoTracking()
                   .SingleOrDefaultAsync(checkup => checkup.Id == id.Value)
               ?? BlankReportRecord();
    }

    private static EmployeeHealthCheckup BlankReportRecord()
    {
        return new EmployeeHealthCheckup
        {
            CreatedAt = DateTime.Now,
            CheckupDate = DateTime.Now
        };
    }

    private async Task<int> NextRegistrationNumberAsync()
    {
        var yearPrefix = DateTime.Now.Year * 100000;
        var nextSequence = ((await context.EmployeeHealthCheckups
            .Where(checkup => checkup.RegnNo >= yearPrefix && checkup.RegnNo < yearPrefix + 100000)
            .MaxAsync(checkup => (int?)checkup.RegnNo)) ?? yearPrefix) - yearPrefix + 1;

        return yearPrefix + nextSequence;
    }
}
