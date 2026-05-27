using ClosedXML.Excel;
using HealthCamp.UI.Data;
using HealthCamp.UI.Models;
using HealthCamp.UI.Services;
using HealthCamp.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Globalization;

namespace HealthCamp.UI.Controllers;

[Authorize(Roles = "Admin,Viewer")]
public class ReportsController(HealthCampDbContext context) : Controller
{
    private static readonly ConcurrentDictionary<string, RangeReportJobState> RangeReportJobs = new();
    private static readonly TimeSpan RangeReportJobRetention = TimeSpan.FromMinutes(30);

    public async Task<IActionResult> Index(long? fromRegistration, long? toRegistration)
    {
        var model = new ReportsIndexViewModel
        {
            FromRegistration = fromRegistration,
            ToRegistration = toRegistration,
            HasRangeSearch = fromRegistration.HasValue && toRegistration.HasValue
        };

        if (model.HasRangeSearch)
        {
            var from = fromRegistration.GetValueOrDefault();
            var to = toRegistration.GetValueOrDefault();

            if (from > to)
            {
                TempData["ToastError"] = "From Registration cannot be greater than To Registration.";
            }
            else
            {
                model.TotalRangeRecords = await RangeQuery(from, to).CountAsync();
            }
        }

        ViewBag.TotalRecords = await context.EmployeeHealthCheckups.CountAsync();
        ViewBag.TotalUsers = await context.Users.CountAsync();
        return View(model);
    }

    public async Task<IActionResult> DownloadPatientReport(DateTime? fromDate, DateTime? toDate)
    {
        if (fromDate is not null && toDate is not null && fromDate.Value.Date > toDate.Value.Date)
        {
            TempData["ToastError"] = "From Date cannot be later than To Date.";
            return RedirectToAction(nameof(Index));
        }

        var query = context.EmployeeHealthCheckups.AsNoTracking();

        if (fromDate is not null)
        {
            var from = fromDate.Value.Date;
            query = query.Where(record => (record.CheckupDate ?? record.CreatedAt) >= from);
        }

        if (toDate is not null)
        {
            var toExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(record => (record.CheckupDate ?? record.CreatedAt) < toExclusive);
        }

        var records = await query
            .OrderBy(record => record.CheckupDate ?? record.CreatedAt)
            .ThenBy(record => record.RegnNo)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Patient Records");
        var columns = typeof(EmployeeHealthCheckup)
            .GetProperties()
            .Where(property => property.PropertyType != typeof(byte[]))
            .ToArray();

        for (var columnIndex = 0; columnIndex < columns.Length; columnIndex++)
        {
            worksheet.Cell(1, columnIndex + 1).Value = columns[columnIndex].Name;
            worksheet.Cell(1, columnIndex + 1).Style.Font.Bold = true;
        }

        for (var rowIndex = 0; rowIndex < records.Count; rowIndex++)
        {
            var record = records[rowIndex];
            for (var columnIndex = 0; columnIndex < columns.Length; columnIndex++)
            {
                SetCellValue(worksheet.Cell(rowIndex + 2, columnIndex + 1), columns[columnIndex].GetValue(record));
            }
        }

        worksheet.SheetView.FreezeRows(1);
        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var fileName = $"PatientRecords_{DateTime.Now:ddMMyyyyHHmm}_Report.xlsx";
        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    public async Task<IActionResult> DownloadRangeReports(long? fromRegistration, long? toRegistration, string? reportType)
    {
        if (!fromRegistration.HasValue || !toRegistration.HasValue)
        {
            TempData["ToastError"] = "Please select From Registration and To Registration.";
            return RedirectToAction(nameof(Index));
        }

        if (fromRegistration.Value > toRegistration.Value)
        {
            TempData["ToastError"] = "From Registration cannot be greater than To Registration.";
            return RedirectToAction(nameof(Index), new { fromRegistration, toRegistration });
        }

        var normalizedType = reportType?.Trim();
        if (normalizedType is not ("Form31A" or "Form30" or "Blood" or "XRay"))
        {
            TempData["ToastError"] = "Invalid report type selected.";
            return RedirectToAction(nameof(Index), new { fromRegistration, toRegistration });
        }

        var records = await RangeQuery(fromRegistration.Value, toRegistration.Value).ToListAsync();
        if (records.Count == 0)
        {
            TempData["ToastWarning"] = "No records found in selected registration range.";
            return RedirectToAction(nameof(Index), new { fromRegistration, toRegistration });
        }

        var pdfDocuments = new List<byte[]>(records.Count);
        foreach (var record in records)
        {
            var pdfBytes = normalizedType switch
            {
                "Form31A" => Form31APdfGenerator.Generate(record),
                "Form30" => Form30PdfGenerator.Generate(record),
                "Blood" => BloodReportPdfGenerator.Generate(record),
                "XRay" => XRayReportPdfGenerator.Generate(record),
                _ => Array.Empty<byte>()
            };

            if (pdfBytes.Length > 0)
            {
                pdfDocuments.Add(pdfBytes);
            }
        }

        var mergedPdf = PdfMergeService.Merge(pdfDocuments);
        if (mergedPdf.Length == 0)
        {
            TempData["ToastWarning"] = "No report content available for selected registration range.";
            return RedirectToAction(nameof(Index), new { fromRegistration, toRegistration });
        }

        var mergedFileName = $"Registration_{fromRegistration.Value}_{toRegistration.Value}_{normalizedType}_{DateTime.Now:ddMMyyyyHHmm}.pdf";
        return File(mergedPdf, "application/pdf", mergedFileName);
    }

    [HttpPost]
    public async Task<IActionResult> StartRangeReportGeneration(long? fromRegistration, long? toRegistration, string? reportType)
    {
        CleanupRangeReportJobs();

        if (!fromRegistration.HasValue || !toRegistration.HasValue)
        {
            return BadRequest(new { message = "Please select From Registration and To Registration." });
        }

        if (fromRegistration.Value > toRegistration.Value)
        {
            return BadRequest(new { message = "From Registration cannot be greater than To Registration." });
        }

        var normalizedType = reportType?.Trim();
        if (normalizedType is not ("Form31A" or "Form30" or "Blood" or "XRay"))
        {
            return BadRequest(new { message = "Invalid report type selected." });
        }

        var records = await RangeQuery(fromRegistration.Value, toRegistration.Value).ToListAsync();
        if (records.Count == 0)
        {
            return BadRequest(new { message = "No records found in selected registration range." });
        }

        var nowUtc = DateTime.UtcNow;
        var jobId = Guid.NewGuid().ToString("N");
        var job = new RangeReportJobState(
            jobId,
            normalizedType,
            ReportDisplayName(normalizedType),
            fromRegistration.Value,
            toRegistration.Value,
            records.Count,
            nowUtc,
            nowUtc.Add(RangeReportJobRetention));

        RangeReportJobs[jobId] = job;
        _ = Task.Run(() => GenerateRangeReportJob(jobId, records, normalizedType));

        return Json(new
        {
            jobId,
            reportName = job.ReportDisplayName,
            totalRecords = records.Count
        });
    }

    [HttpGet]
    public IActionResult GetRangeReportGenerationStatus(string? jobId)
    {
        CleanupRangeReportJobs();

        if (string.IsNullOrWhiteSpace(jobId) || !RangeReportJobs.TryGetValue(jobId, out var job))
        {
            return NotFound(new { message = "Report generation job not found." });
        }

        lock (job.SyncRoot)
        {
            return Json(new
            {
                jobId = job.JobId,
                status = job.Status,
                reportName = job.ReportDisplayName,
                totalRecords = job.TotalRecords,
                processedRecords = job.ProcessedRecords,
                progressPercent = job.ProgressPercent,
                errorMessage = job.ErrorMessage,
                isCompleted = job.Status == "Completed",
                isFailed = job.Status == "Failed"
            });
        }
    }

    [HttpGet]
    public IActionResult DownloadRangeReportGeneration(string? jobId)
    {
        CleanupRangeReportJobs();

        if (string.IsNullOrWhiteSpace(jobId) || !RangeReportJobs.TryGetValue(jobId, out var job))
        {
            TempData["ToastError"] = "Report generation job not found.";
            return RedirectToAction(nameof(Index));
        }

        lock (job.SyncRoot)
        {
            if (job.Status != "Completed" || job.MergedPdf is null || job.MergedPdf.Length == 0)
            {
                TempData["ToastWarning"] = job.Status == "Failed"
                    ? (job.ErrorMessage ?? "Report generation failed.")
                    : "Report is not ready yet.";
                return RedirectToAction(nameof(Index), new { fromRegistration = job.FromRegistration, toRegistration = job.ToRegistration });
            }

            job.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
            return File(job.MergedPdf, "application/pdf", job.FileName ?? "Report.pdf");
        }
    }

    private IQueryable<EmployeeHealthCheckup> RangeQuery(long fromRegistration, long toRegistration)
    {
        return context.EmployeeHealthCheckups
            .AsNoTracking()
            .Where(record => record.RegnNo.HasValue && record.RegnNo.Value >= fromRegistration && record.RegnNo.Value <= toRegistration)
            .OrderBy(record => record.RegnNo)
            .ThenBy(record => record.CheckupDate ?? record.CreatedAt);
    }

    private static string BuildReportFileName(EmployeeHealthCheckup record, string reportType)
    {
        var employeeName = string.IsNullOrWhiteSpace(record.EmployeeName) ? "Employee" : record.EmployeeName.Trim();
        var safeName = string.Join("_", employeeName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries))
            .Replace(' ', '_');
        var reportDate = (record.CheckupDate ?? record.CreatedAt).ToString("ddMMyyHHmm", CultureInfo.InvariantCulture);
        return reportType switch
        {
            "Form31A" => $"{safeName}_{reportDate}_Form31A",
            "Form30" => $"{safeName}_{reportDate}_Form30",
            "Blood" => $"{safeName}_{reportDate}_Blood",
            "XRay" => $"{safeName}_{reportDate}_X-Ray",
            _ => $"{safeName}_{reportDate}_Report"
        };
    }

    private static void GenerateRangeReportJob(string jobId, IReadOnlyList<EmployeeHealthCheckup> records, string reportType)
    {
        if (!RangeReportJobs.TryGetValue(jobId, out var job))
        {
            return;
        }

        try
        {
            lock (job.SyncRoot)
            {
                job.Status = "Processing";
                job.ProgressPercent = 0;
                job.ProcessedRecords = 0;
                job.ErrorMessage = null;
                job.UpdatedAtUtc = DateTime.UtcNow;
            }

            var generated = new List<byte[]>(records.Count);
            for (var index = 0; index < records.Count; index++)
            {
                var record = records[index];
                var pdfBytes = reportType switch
                {
                    "Form31A" => Form31APdfGenerator.Generate(record),
                    "Form30" => Form30PdfGenerator.Generate(record),
                    "Blood" => BloodReportPdfGenerator.Generate(record),
                    "XRay" => XRayReportPdfGenerator.Generate(record),
                    _ => Array.Empty<byte>()
                };

                if (pdfBytes.Length > 0)
                {
                    generated.Add(pdfBytes);
                }

                lock (job.SyncRoot)
                {
                    job.ProcessedRecords = index + 1;
                    var recordProgress = (int)Math.Round((double)job.ProcessedRecords / Math.Max(job.TotalRecords, 1) * 95d, MidpointRounding.AwayFromZero);
                    job.ProgressPercent = Math.Min(recordProgress, 95);
                    job.UpdatedAtUtc = DateTime.UtcNow;
                }
            }

            var merged = PdfMergeService.Merge(generated);
            if (merged.Length == 0)
            {
                throw new InvalidOperationException("No report content available for selected registration range.");
            }

            lock (job.SyncRoot)
            {
                job.MergedPdf = merged;
                job.ProgressPercent = 100;
                job.Status = "Completed";
                job.FileName = $"Registration_{job.FromRegistration}_{job.ToRegistration}_{reportType}_{DateTime.Now:ddMMyyyyHHmm}.pdf";
                job.UpdatedAtUtc = DateTime.UtcNow;
                job.ExpiresAtUtc = DateTime.UtcNow.Add(RangeReportJobRetention);
            }
        }
        catch (Exception exception)
        {
            lock (job.SyncRoot)
            {
                job.Status = "Failed";
                job.ErrorMessage = exception.Message;
                job.UpdatedAtUtc = DateTime.UtcNow;
                job.ExpiresAtUtc = DateTime.UtcNow.Add(RangeReportJobRetention);
            }
        }
    }

    private static string ReportDisplayName(string reportType)
    {
        return reportType switch
        {
            "Form31A" => "Form 31A",
            "Form30" => "Form 30",
            "Blood" => "Blood Report",
            "XRay" => "X-Ray Report",
            _ => "Report"
        };
    }

    private static void CleanupRangeReportJobs()
    {
        var nowUtc = DateTime.UtcNow;
        foreach (var (jobId, job) in RangeReportJobs)
        {
            if (job.ExpiresAtUtc > nowUtc)
            {
                continue;
            }

            RangeReportJobs.TryRemove(jobId, out _);
        }
    }

    private static void SetCellValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                cell.Value = string.Empty;
                break;
            case DateOnly dateOnly:
                cell.Value = dateOnly.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = "dd-MM-yyyy";
                break;
            case DateTime dateTime:
                cell.Value = dateTime;
                cell.Style.DateFormat.Format = "dd-MM-yyyy hh:mm";
                break;
            case decimal number:
                cell.Value = number;
                break;
            case int number:
                cell.Value = number;
                break;
            case long number:
                cell.Value = number;
                break;
            case bool flag:
                cell.Value = flag;
                break;
            default:
                cell.Value = value.ToString() ?? string.Empty;
                break;
        }
    }

    private sealed class RangeReportJobState(
        string jobId,
        string reportType,
        string reportDisplayName,
        long fromRegistration,
        long toRegistration,
        int totalRecords,
        DateTime createdAtUtc,
        DateTime expiresAtUtc)
    {
        public object SyncRoot { get; } = new();
        public string JobId { get; } = jobId;
        public string ReportType { get; } = reportType;
        public string ReportDisplayName { get; } = reportDisplayName;
        public long FromRegistration { get; } = fromRegistration;
        public long ToRegistration { get; } = toRegistration;
        public int TotalRecords { get; } = totalRecords;
        public int ProcessedRecords { get; set; }
        public int ProgressPercent { get; set; }
        public string Status { get; set; } = "Queued";
        public string? ErrorMessage { get; set; }
        public byte[]? MergedPdf { get; set; }
        public string? FileName { get; set; }
        public DateTime CreatedAtUtc { get; } = createdAtUtc;
        public DateTime UpdatedAtUtc { get; set; } = createdAtUtc;
        public DateTime ExpiresAtUtc { get; set; } = expiresAtUtc;
    }
}
