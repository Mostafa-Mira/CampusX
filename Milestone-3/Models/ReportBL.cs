using CampusX.Data.DbContexts;
using CampusX.Enums;
using Microsoft.EntityFrameworkCore;
using CampusX.Data.Repositories;
using CampusX.Services;
using CampusX.ViewModel;

namespace CampusX.Models;

public class ReportBL
{
    private readonly CampusXDbContext _context;

    private readonly IReportRepository _reports;
    private readonly DevelopmentTesterAccess _testers;
    public ReportBL(CampusXDbContext context, IReportRepository reports, DevelopmentTesterAccess testers)
    {
        _context = context;
        _reports = reports;
        _testers = testers;
    }

    public async Task<AdminReportDirectoryViewModel> GetDirectoryAsync(ReportQuery query, CancellationToken cancellationToken)
    {
        var total = await _reports.CountAsync(query, cancellationToken);
        var pages = Math.Max(1, (int)Math.Ceiling(total / 20d));
        var page = Math.Clamp(query.PageNumber, 1, pages);
        return new(query, await _reports.ReadPageAsync(query, (page - 1) * 20, 20, cancellationToken), total, page, pages);
    }

    public Task<AdminReportViewModel?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        _reports.FindAsync(id, cancellationToken);

    public async Task<ReportSubmissionViewModel?> PrepareAsync(Guid reporterId, ReportTargetType type, Guid id,
        SubmitReportViewModel input, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(type) || (type == ReportTargetType.User && id == reporterId))
            return null;
        var name = await _reports.TargetNameAsync(type, id, cancellationToken);
        return name is null ? null : new(type, id, name, input);
    }

    public Report AddForProduct(Guid reporterId, Guid productId, string reason)
    {
        RequireReporter(reporterId, reason);
        if (!_context.Products.Any(product => product.Id == productId && !product.IsDeleted))
            throw new InvalidOperationException("Product not found.");

        var report = new Report
        {
            ReporterId = reporterId,
            TargetProductId = productId,
            Reason = reason.Trim()
        };
        _context.Reports.Add(report);
        _context.SaveChanges();
        return report;
    }

    public Report AddForUser(Guid reporterId, Guid targetUserId, string reason)
    {
        RequireReporter(reporterId, reason);
        if (reporterId == targetUserId ||
            !_context.ApplicationUsers.Any(user => user.Id == targetUserId))
            throw new InvalidOperationException("Invalid reported user.");

        var report = new Report
        {
            ReporterId = reporterId,
            TargetUserId = targetUserId,
            Reason = reason.Trim()
        };
        _context.Reports.Add(report);
        _context.SaveChanges();
        return report;
    }

    public List<Report> GetAll(Guid adminId)
    {
        ApplicationUserBL.RequireEligibleAdmin(_context, adminId);
        return _context.Reports.AsNoTracking()
            .Include(report => report.Reporter)
            .Include(report => report.TargetProduct)
            .Include(report => report.TargetUser)
            .OrderByDescending(report => report.CreatedAt)
            .ToList();
    }

    public void Handle(Guid adminId, Guid reportId)
    {
        ApplicationUserBL.RequireEligibleAdmin(_context, adminId);
        var updated = _context.Reports.Where(report => report.Id == reportId && report.Status == ReportStatus.Pending)
            .ExecuteUpdate(update => update.SetProperty(report => report.Status, ReportStatus.Reviewed));
        if (updated == 0 && !_context.Reports.Any(report => report.Id == reportId))
            throw new InvalidOperationException("Report not found.");
    }

    private void RequireReporter(Guid reporterId, string reason)
    {
        ApplicationUserBL.RequireEligibleRole(_context, reporterId, UserRole.Student, _testers);
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A reason is required.", nameof(reason));
    }

}
