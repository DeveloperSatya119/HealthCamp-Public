using HealthCamp.UI.Data;
using HealthCamp.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Controllers;

[Authorize(Policy = "AdminOnly")]
public class LogsController(HealthCampDbContext context) : Controller
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;

    public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 5, MaxPageSize);

        var query = context.ApplicationLogs
            .AsNoTracking()
            .OrderByDescending(log => log.CreatedAtUtc);

        var totalLogs = await query.CountAsync();
        var totalPages = totalLogs == 0
            ? 1
            : (int)Math.Ceiling(totalLogs / (double)pageSize);

        page = Math.Min(page, totalPages);

        var logs = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(new ApplicationLogIndexViewModel
        {
            Logs = logs,
            Page = page,
            PageSize = pageSize,
            TotalLogs = totalLogs
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(long id, int page = 1, int pageSize = DefaultPageSize)
    {
        var log = await context.ApplicationLogs.FindAsync(id);
        if (log is not null)
        {
            context.ApplicationLogs.Remove(log);
            await context.SaveChangesAsync();
            TempData["ToastSuccess"] = "Exception log deleted successfully.";
        }
        else
        {
            TempData["ToastWarning"] = "Exception log was not found.";
        }

        return RedirectToAction(nameof(Index), new { page, pageSize });
    }
}
