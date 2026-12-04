using System.ComponentModel.DataAnnotations;
using CampusX.Enums;

namespace CampusX.ViewModel;

public sealed class AdminRoleQuery
{
    [StringLength(256)] public string? Search { get; set; }
    [Range(1, int.MaxValue)] public int PageNumber { get; set; } = 1;
}
public sealed class AdminRoleAccountViewModel
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = "";
    public string? Email { get; init; }
    public UserRole Role { get; init; }
    public bool IsBlocked { get; init; }
    public bool UniversityEmailConfirmed { get; init; }
    public string? UniversityEmail { get; init; }
    public string? VerifiedUniversityEmail { get; init; }
    public bool Eligible => !IsBlocked && Models.StudentUniversities.HasVerifiedEmail(
        UniversityEmail, VerifiedUniversityEmail, UniversityEmailConfirmed);
}
public sealed record AdminRoleDirectoryViewModel(AdminRoleQuery Query, IReadOnlyList<AdminRoleAccountViewModel> Accounts,
    int Total, int PageNumber, int PageCount, Guid ActorId);
