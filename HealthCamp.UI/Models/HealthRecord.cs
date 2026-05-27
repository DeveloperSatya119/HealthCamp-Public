using System.ComponentModel.DataAnnotations;

namespace HealthCamp.UI.Models;

public class HealthRecord
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string PatientName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Range(0, 130)]
    public int Age { get; set; }

    [StringLength(20)]
    public string Gender { get; set; } = string.Empty;

    [StringLength(20)]
    public string BloodPressure { get; set; } = string.Empty;

    [Range(0, 1000)]
    public decimal WeightKg { get; set; }

    [Range(0, 300)]
    public decimal HeightCm { get; set; }

    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;

    public byte[]? Photo { get; set; }

    [StringLength(100)]
    public string? PhotoContentType { get; set; }

    public byte[]? Signature { get; set; }

    [StringLength(100)]
    public string? SignatureContentType { get; set; }

    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;

    public int CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }
}
