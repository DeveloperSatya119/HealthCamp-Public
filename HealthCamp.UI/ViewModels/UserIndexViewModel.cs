using HealthCamp.UI.Models;

namespace HealthCamp.UI.ViewModels;

public class UserIndexViewModel
{
    public List<AppUser> Users { get; set; } = [];
    public UserFormViewModel CreateForm { get; set; } = new();
    public UserFormViewModel? EditForm { get; set; }
    public string? ActiveModalId { get; set; }
}
