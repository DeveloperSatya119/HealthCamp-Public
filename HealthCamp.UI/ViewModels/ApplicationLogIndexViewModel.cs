using HealthCamp.UI.Models;

namespace HealthCamp.UI.ViewModels;

public class ApplicationLogIndexViewModel
{
    public IReadOnlyList<ApplicationLog> Logs { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalLogs { get; set; }

    public int TotalPages => TotalLogs == 0
        ? 1
        : (int)Math.Ceiling(TotalLogs / (double)PageSize);

    public int FirstItem => TotalLogs == 0
        ? 0
        : ((Page - 1) * PageSize) + 1;

    public int LastItem => Math.Min(Page * PageSize, TotalLogs);
}
