using System.ComponentModel.DataAnnotations;
using CampusX.Enums;

namespace CampusX.ViewModel;

public enum ReportTargetType { Product, User }
public sealed class SubmitReportViewModel
{
    [Required] public string Reason { get; set; } = "";
}
public sealed record ReportSubmissionViewModel(ReportTargetType Type, Guid TargetId, string TargetName,
    SubmitReportViewModel Input);
public sealed class ReportQuery
{
    public ReportStatus? Status { get; set; }
    [Range(1, int.MaxValue)] public int PageNumber { get; set; } = 1;
}
public sealed class AdminReportViewModel
{
    public Guid Id { get; init; }
    public Guid ReporterId { get; init; }
    public string ReporterName { get; init; } = "";
    public Guid? ProductId { get; init; }
    public Guid? UserId { get; init; }
    public bool TargetIsStudent { get; init; }
    public string TargetName { get; init; } = "";
    public string Reason { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public ReportStatus Status { get; init; }
    public string TargetType => ProductId.HasValue ? "Product" : "User";
    public string ReasonSummary => Reason.Length > 120 ? Reason[..120] + "…" : Reason;
}
public sealed record AdminReportDirectoryViewModel(ReportQuery Query, IReadOnlyList<AdminReportViewModel> Reports,
    int Total, int PageNumber, int PageCount);
