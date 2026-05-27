using HealthCamp.UI.Data;
using HealthCamp.UI.Models;

namespace HealthCamp.UI.Services;

public class ApplicationLogService(HealthCampDbContext context, IHttpContextAccessor httpContextAccessor)
    : IApplicationLogService
{
    public async Task LogAsync(
        string eventName,
        string message,
        string level = "Information",
        string? path = null,
        string? httpMethod = null,
        int? statusCode = null,
        long? elapsedMilliseconds = null)
    {
        try
        {
            var httpContext = httpContextAccessor.HttpContext;

            context.ApplicationLogs.Add(new ApplicationLog
            {
                CreatedAtUtc = DateTime.UtcNow,
                Level = level,
                EventName = eventName,
                Message = message,
                UserAgent = httpContext?.Request.Headers.UserAgent.ToString(),
                Path = path ?? httpContext?.Request.Path.Value,
                HttpMethod = httpMethod ?? httpContext?.Request.Method,
                StatusCode = statusCode,
                ElapsedMilliseconds = elapsedMilliseconds
            });

            await context.SaveChangesAsync();
        }
        catch
        {
            // Logging must never block the user workflow.
        }
    }
}
