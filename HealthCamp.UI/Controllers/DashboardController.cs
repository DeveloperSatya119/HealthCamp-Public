using System.Security.Claims;
using HealthCamp.UI.Data;
using HealthCamp.UI.Models;
using HealthCamp.UI.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Controllers;

[Authorize(Roles = "Admin,Viewer,User")]
public class DashboardController(HealthCampDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var todayUtc = DateTime.UtcNow.Date;
        var currentUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedUserId)
            ? parsedUserId
            : (int?)null;
        var currentUser = currentUserId is null
            ? null
            : await context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == currentUserId);

        var model = new AdminDashboardViewModel
        {
            TotalRecords = await context.EmployeeHealthCheckups.CountAsync(),
            TotalUsers = await context.Users.CountAsync(),
            ActiveUsers = await context.Users.CountAsync(user => user.IsActive),
            AdminUsers = await context.Users.CountAsync(user => user.Role == UserRole.Admin),
            TodayRecords = await context.EmployeeHealthCheckups.CountAsync(record => record.CreatedAt >= todayUtc),
            LatestRecordAtUtc = await context.EmployeeHealthCheckups
                .OrderByDescending(record => record.CreatedAt)
                .Select(record => (DateTime?)record.CreatedAt)
                .FirstOrDefaultAsync(),
            CurrentUserName = currentUser?.FullName,
            CurrentUserNameForLogin = currentUser?.UserName,
            CurrentUserRole = currentUser?.Role.ToString(),
            CurrentUserCreatedAtUtc = currentUser?.CreatedAtUtc,
            CurrentUserIsActive = currentUser?.IsActive
        };

        return View(model);
    }
}
