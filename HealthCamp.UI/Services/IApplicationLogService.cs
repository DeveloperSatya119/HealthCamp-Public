namespace HealthCamp.UI.Services;

public interface IApplicationLogService
{
    Task LogAsync(
        string eventName,
        string message,
        string level = "Information",
        string? path = null,
        string? httpMethod = null,
        int? statusCode = null,
        long? elapsedMilliseconds = null);
}
