using System.ComponentModel.DataAnnotations;

namespace HealthCamp.UI.ViewModels;

public class HealthRecordFormViewModel
{
    public int Id { get; set; }

    public long? SavedRecordId { get; set; }

    public int? NextRegnNo { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Patient name")]
    public string PatientName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "ECd")]
    public string Ecd { get; set; } = string.Empty;

    [Required, StringLength(20)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Range(0, 130)]
    public int Age { get; set; }

    [StringLength(20)]
    public string Gender { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Blood pressure")]
    public string BloodPressure { get; set; } = string.Empty;

    [Range(0, 1000)]
    [Display(Name = "Weight (kg)")]
    public decimal WeightKg { get; set; }

    [Range(0, 300)]
    [Display(Name = "Height (cm)")]
    public decimal HeightCm { get; set; }

    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;

    public string? CapturedPhotoDataUrl { get; set; }

    public IFormFile? PhotoUpload { get; set; }

    [Required]
    public IFormFile? SignatureUpload { get; set; }
}
