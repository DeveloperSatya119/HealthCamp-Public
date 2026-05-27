using System.ComponentModel.DataAnnotations;
using HealthCamp.UI.Models;

namespace HealthCamp.UI.ViewModels;

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(180)]
    [Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required]
    public UserRole Role { get; set; } = UserRole.User;

    public bool IsActive { get; set; } = true;
}
