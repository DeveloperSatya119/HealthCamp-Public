using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthCamp.UI.Models;

public class EmployeeHealthCheckup
{
    public long Id { get; set; }
    public int? RegnNo { get; set; }
    public DateTime? CheckupDate { get; set; }

    [StringLength(150)]
    public string EmployeeName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? EmployeeDistinguishingNo { get; set; }

    [StringLength(50)]
    public string? EmpCode { get; set; }

    [StringLength(12)]
    public string? AadhaarNo { get; set; }

    [StringLength(200)]
    public string? FactoryName { get; set; }

    [StringLength(200)]
    public string? ContractorName { get; set; }

    [StringLength(10)]
    public string? Sex { get; set; }

    [StringLength(15)]
    public string? Mobile { get; set; }

    [StringLength(150)]
    public string? FatherHusbandName { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    public DateOnly? DateOfBirth { get; set; }
    public int? Age { get; set; }

    [StringLength(200)]
    public string? IdentificationMark { get; set; }

    [StringLength(150)]
    public string? NatureOfJob { get; set; }

    [StringLength(150)]
    public string? Department { get; set; }

    public int? YearOfEmployment { get; set; }
    public int? EmploymentYears { get; set; }

    [StringLength(50)]
    public string? Health { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? HeightCM { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? WeightKG { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? BMI { get; set; }

    [StringLength(10)]
    public string? BloodGroup { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? RBS { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? HB { get; set; }

    [StringLength(50)]
    public string? EyeVision { get; set; }

    [StringLength(10)]
    public string? UseOfGlass { get; set; }

    [StringLength(20)]
    public string? DistanceVisionRE { get; set; }

    [StringLength(20)]
    public string? DistanceVisionLE { get; set; }

    [StringLength(20)]
    public string? NearVisionRE { get; set; }

    [StringLength(20)]
    public string? NearVisionLE { get; set; }

    [StringLength(50)]
    public string? ColorVision { get; set; }

    [StringLength(50)]
    public string? Hearing { get; set; }

    [StringLength(50)]
    public string? Audiometry { get; set; }

    [StringLength(50)]
    public string? RightEarDB { get; set; }

    [StringLength(50)]
    public string? LeftEarDB { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? Inspiration { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? Expiration { get; set; }

    public int? RespiratoryRatePerMin { get; set; }

    [StringLength(50)]
    public string? PFT { get; set; }

    [StringLength(50)]
    public string? FVC { get; set; }

    [StringLength(50)]
    public string? FEV1FVC { get; set; }

    [StringLength(50)]
    public string? XRay { get; set; }

    [StringLength(300)]
    public string? RespiratoryRemark { get; set; }

    public int? PulseRatePerMin { get; set; }
    public int? BPSystolicMMHG { get; set; }
    public int? BPDiastolicMMHG { get; set; }

    [StringLength(50)]
    public string? HeartSound { get; set; }

    [StringLength(50)]
    public string? ECG { get; set; }

    [StringLength(300)]
    public string? CardiovascularRemark { get; set; }

    [StringLength(50)]
    public string? Tenderness { get; set; }

    [StringLength(50)]
    public string? Liver { get; set; }

    [StringLength(50)]
    public string? Spleen { get; set; }

    [StringLength(50)]
    public string? NervousSystem { get; set; }

    [StringLength(50)]
    public string? HistoryOfFits { get; set; }

    [StringLength(50)]
    public string? Epilepsy { get; set; }

    [StringLength(300)]
    public string? MentalHealthRemark { get; set; }

    [StringLength(50)]
    public string? LocomotorSystem { get; set; }

    [StringLength(50)]
    public string? SkinCondition { get; set; }

    [StringLength(50)]
    public string? Hernia { get; set; }

    [StringLength(50)]
    public string? Hydrocele { get; set; }

    [StringLength(300)]
    public string? PresentComplaint { get; set; }

    [StringLength(50)]
    public string? HeartDisease { get; set; }

    [StringLength(50)]
    public string? Hypertension { get; set; }

    [StringLength(50)]
    public string? DiabetesMellitus { get; set; }

    [StringLength(50)]
    public string? SummaryEpilepsy { get; set; }

    [StringLength(50)]
    public string? TB { get; set; }

    [StringLength(300)]
    public string? Others { get; set; }

    [StringLength(50)]
    public string? OccupationalDisease { get; set; }

    public string? FurtherInvestigationRecommendation { get; set; }
    public byte[]? Photo { get; set; }

    [StringLength(100)]
    public string? PhotoContentType { get; set; }

    public byte[]? Signature { get; set; }

    [StringLength(100)]
    public string? SignatureContentType { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? CreatedByUserId { get; set; }

    [StringLength(120)]
    public string? CreatedByName { get; set; }

    public DateTime? CreatedDate { get; set; }

    public int? UpdatedByUserId { get; set; }

    [StringLength(120)]
    public string? UpdatedByName { get; set; }

    public DateTime? UpdatedDate { get; set; }
}
