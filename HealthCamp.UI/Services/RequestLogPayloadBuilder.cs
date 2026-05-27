using System.Security.Claims;
using System.Text.Json;

namespace HealthCamp.UI.Services;

public static class RequestLogPayloadBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public static string Build(HttpContext httpContext)
    {
        var request = httpContext.Request;
        var form = request.HasFormContentType ? request.Form : null;

        var payload = new
        {
            request.Method,
            Path = request.Path.Value,
            Query = request.Query.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.ToString()),
            RouteValues = request.RouteValues.ToDictionary(
                pair => pair.Key,
                pair => pair.Value?.ToString()),
            Form = form?.ToDictionary(
                pair => pair.Key,
                pair => SafeValue(pair.Key, pair.Value.ToString())),
            Files = form?.Files.Select(file => new
            {
                file.Name,
                file.FileName,
                file.ContentType,
                file.Length
            }),
            User = new
            {
                Id = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier),
                Name = httpContext.User.Identity?.Name,
                Role = httpContext.User.FindFirstValue(ClaimTypes.Role)
            },
            RemoteIpAddress = httpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = request.Headers.UserAgent.ToString(),
            LoggedAtUtc = DateTime.UtcNow
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private static string SafeValue(string key, string value)
    {
        if (key.Contains("password", StringComparison.OrdinalIgnoreCase)
            || key.Equals("__RequestVerificationToken", StringComparison.OrdinalIgnoreCase))
        {
            return "[redacted]";
        }

        if (key.Contains("PhotoDataUrl", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ImageDataUrl", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : $"[redacted data URL, length: {value.Length}]";
        }

        return value;
    }
}
