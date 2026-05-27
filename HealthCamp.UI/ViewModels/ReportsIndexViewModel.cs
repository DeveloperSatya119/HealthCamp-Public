namespace HealthCamp.UI.ViewModels;

public class ReportsIndexViewModel
{
    public long? FromRegistration { get; set; }

    public long? ToRegistration { get; set; }

    public bool HasRangeSearch { get; set; }

    public int TotalRangeRecords { get; set; }
}
