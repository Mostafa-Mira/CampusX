using CampusX.ViewModel;

namespace CampusX.Data.Repositories;

public interface IReportRepository
{
    Task<int> CountAsync(ReportQuery query, CancellationToken cancellationToken);
    Task<List<AdminReportViewModel>> ReadPageAsync(ReportQuery query, int offset, int pageSize, CancellationToken cancellationToken);
    Task<AdminReportViewModel?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<string?> TargetNameAsync(ReportTargetType type, Guid id, CancellationToken cancellationToken);
}
