using System.Diagnostics;
using HealthCamp.UI.Services;

namespace HealthCamp.UI.Middleware;

public class RequestLoggingMiddleware(RequestDelegate next)
{
    private static readonly string[] IgnoredPrefixes =
    [
        "/css/",
        "/js/",
        "/lib/",
        "/favicon"
    ];

    public async Task InvokeAsync(HttpContext context, IApplicationLogService applicationLogService)
    {
        if (ShouldIgnore(context.Request.Path))
        {
            await next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            await applicationLogService.LogAsync(
                "UnhandledException",
                exception.ToString(),
                "Error",
                path: context.Request.Path.Value,
                httpMethod: context.Request.Method,
                statusCode: 500,
                elapsedMilliseconds: stopwatch.ElapsedMilliseconds);

            throw;
        }
    }

    private static bool ShouldIgnore(PathString path)
    {
        var value = path.Value;
        return string.IsNullOrWhiteSpace(value)
               || IgnoredPrefixes.Any(prefix => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}
