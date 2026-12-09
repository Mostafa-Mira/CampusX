using System.ComponentModel.DataAnnotations;

namespace CampusX.ViewModel;

public sealed class EditProfileViewModel
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;
}
