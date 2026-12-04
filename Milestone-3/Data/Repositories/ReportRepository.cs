using CampusX.Data.DbContexts;
using CampusX.Models;
using CampusX.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace CampusX.Data.Repositories;

public sealed class ReportRepository(CampusXDbContext context) : IReportRepository
{
    private IQueryable<Report> Filter(ReportQuery query) => context.Reports.AsNoTracking()
        .Where(report => query.Status == null || report.Status == query.Status);

    private static IQueryable<AdminReportViewModel> Project(IQueryable<Report> reports) =>
        reports.Select(report => new AdminReportViewModel
        {
            Id = report.Id, ReporterId = report.ReporterId, ReporterName = report.Reporter.FullName,
            ProductId = report.TargetProductId, UserId = report.TargetUserId,
            TargetIsStudent = report.TargetUser != null && report.TargetUser.Role == CampusX.Enums.UserRole.Student,
            TargetName = report.TargetProduct != null ? report.TargetProduct.Name :
                report.TargetUser != null ? report.TargetUser.FullName : "Target unavailable",
            Reason = report.Reason, Status = report.Status, CreatedAt = report.CreatedAt
        });

    public Task<int> CountAsync(ReportQuery query, CancellationToken cancellationToken) => Filter(query).CountAsync(cancellationToken);
    public Task<List<AdminReportViewModel>> ReadPageAsync(ReportQuery query, int offset, int pageSize, CancellationToken cancellationToken) =>
        Project(Filter(query).OrderByDescending(report => report.CreatedAt).ThenBy(report => report.Id)
            .Skip(offset).Take(pageSize)).ToListAsync(cancellationToken);
    public Task<AdminReportViewModel?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Project(context.Reports.AsNoTracking().Where(report => report.Id == id)).FirstOrDefaultAsync(cancellationToken);
    public Task<string?> TargetNameAsync(ReportTargetType type, Guid id, CancellationToken cancellationToken) =>
        type == ReportTargetType.Product
            ? context.Products.Where(product => product.Id == id && !product.IsDeleted).Select(product => product.Name).FirstOrDefaultAsync(cancellationToken)
            : context.ApplicationUsers.Where(user => user.Id == id).Select(user => user.FullName).FirstOrDefaultAsync(cancellationToken);
}
