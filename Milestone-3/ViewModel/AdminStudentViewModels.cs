using System.ComponentModel.DataAnnotations;
using CampusX.Enums;
using CampusX.Models;

namespace CampusX.ViewModel;

public enum AdminStudentAccountFilter { All, Active, Blocked }
public enum AdminStudentVerificationFilter { All, Verified, Unverified }
public enum AdminStudentSort { Newest, Oldest, NameAscending, NameDescending }

public sealed class AdminStudentQuery
{
    [StringLength(256)]
    public string? Search { get; set; }
    public AdminStudentAccountFilter AccountStatus { get; set; }
    public AdminStudentVerificationFilter Verification { get; set; }
    public AdminStudentSort Sort { get; set; }
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) ||
        AccountStatus != AdminStudentAccountFilter.All || Verification != AdminStudentVerificationFilter.All;
}

public sealed class AdminStudentDirectoryViewModel
{
    public required AdminStudentQuery Query { get; init; }
    public IReadOnlyList<AdminStudentViewModel> Students { get; init; } = [];
    public int Total { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageCount { get; init; } = 1;
}

public sealed class AdminStudentViewModel
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? UniversityChoice { get; init; }
    public bool IsUniversityVerified { get; init; }
    public bool IsBlocked { get; init; }
    public DateTime CreatedAt { get; init; }
    public int ProductCount { get; init; }

    public string DisplayName => string.IsNullOrWhiteSpace(FullName) ? "Name not recorded" : FullName;
    public string University => StudentUniversities.Names.Contains(UniversityChoice, StringComparer.Ordinal)
            ? UniversityChoice! : "Not recorded";
}

public sealed record AdminStudentDetailsViewModel(
    AdminStudentViewModel Student, IReadOnlyList<AdminStudentListingViewModel> Listings,
    int ListingsPageNumber, int ListingsPageCount);

public sealed record AdminStudentListingViewModel(Guid Id, string Name, ProductStatus Status);
