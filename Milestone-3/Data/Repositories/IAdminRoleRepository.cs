using CampusX.ViewModel;
using CampusX.Enums;
using Microsoft.EntityFrameworkCore.Storage;

namespace CampusX.Data.Repositories;

public interface IAdminRoleRepository
{
    Task<int> CountAsync(AdminRoleQuery query, CancellationToken cancellationToken);
    Task<List<AdminRoleAccountViewModel>> ReadPageAsync(AdminRoleQuery query, int offset, CancellationToken cancellationToken);
    Task<AdminRoleAccountViewModel?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<IDbContextTransaction> BeginChangeAsync(CancellationToken cancellationToken);
    Task<int> CountAdminsAsync(CancellationToken cancellationToken);
    Task<bool> ChangeAsync(Guid id, UserRole expected, UserRole role, CancellationToken cancellationToken);
}
