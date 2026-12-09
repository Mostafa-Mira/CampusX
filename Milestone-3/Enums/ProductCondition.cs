using System.ComponentModel.DataAnnotations;

namespace CampusX.Enums;

public enum ProductCondition
{
    New = 1,
    [Display(Name = "Like new")]
    LikeNew = 2,
    Good = 3,
    Fair = 4
}
