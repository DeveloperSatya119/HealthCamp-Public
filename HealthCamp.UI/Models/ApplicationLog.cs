using System.ComponentModel.DataAnnotations;

namespace HealthCamp.UI.Models;

public class ApplicationLog
{
    public long Id { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [Required, StringLength(20)]
    public string Level { get; set; } = "Information";

    [Required, StringLength(120)]
    public string EventName { get; set; } = string.Empty;

    [Required]
    public string Message { get; set; } = string.Empty;

    [StringLength(512)]
    public string? UserAgent { get; set; }

    [StringLength(512)]
    public string? Path { get; set; }

    [StringLength(10)]
    public string? HttpMethod { get; set; }

    public int? StatusCode { get; set; }

    public long? ElapsedMilliseconds { get; set; }
}
