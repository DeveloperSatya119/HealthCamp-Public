namespace HealthCamp.UI.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalRecords { get; set; }
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int AdminUsers { get; set; }
    public int TodayRecords { get; set; }
    public DateTime? LatestRecordAtUtc { get; set; }
    public string? CurrentUserName { get; set; }
    public string? CurrentUserNameForLogin { get; set; }
    public string? CurrentUserRole { get; set; }
    public DateTime? CurrentUserCreatedAtUtc { get; set; }
    public bool? CurrentUserIsActive { get; set; }
}
