using CampusX.ViewModel;

namespace CampusX.Data.Repositories;

public interface IAdminStudentRepository
{
    Task<int> CountAsync(AdminStudentQuery query, CancellationToken cancellationToken);
    Task<List<AdminStudentViewModel>> ReadPageAsync(AdminStudentQuery query, int offset, int pageSize,
        CancellationToken cancellationToken);
    Task<AdminStudentViewModel?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<List<AdminStudentListingViewModel>> ReadListingsAsync(Guid studentId, int offset, int pageSize,
        CancellationToken cancellationToken);
}
