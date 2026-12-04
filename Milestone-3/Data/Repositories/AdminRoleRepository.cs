using CampusX.Data.DbContexts;
using CampusX.Enums;
using CampusX.Models;
using CampusX.ViewModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CampusX.Data.Repositories;

public sealed class AdminRoleRepository(CampusXDbContext context) : IAdminRoleRepository
{
    private IQueryable<ApplicationUser> Filter(AdminRoleQuery query)
    {
        var users = context.ApplicationUsers.AsNoTracking().Where(user => user.Role == UserRole.Student || user.Role == UserRole.Admin);
        if (!string.IsNullOrWhiteSpace(query.Search))
            users = users.Where(user => user.FullName.Contains(query.Search.Trim()) || user.Email!.Contains(query.Search.Trim()));
        return users;
    }
    private static IQueryable<AdminRoleAccountViewModel> Project(IQueryable<ApplicationUser> users) =>
        users.Select(user => new AdminRoleAccountViewModel
        {
            Id = user.Id, FullName = user.FullName, Email = user.Email, Role = user.Role, IsBlocked = user.IsBlocked,
            UniversityEmailConfirmed = user.UniversityEmailConfirmed, UniversityEmail = user.UniversityEmail,
            VerifiedUniversityEmail = user.VerifiedUniversityEmail
        });
    public Task<int> CountAsync(AdminRoleQuery query, CancellationToken cancellationToken) => Filter(query).CountAsync(cancellationToken);
    public Task<List<AdminRoleAccountViewModel>> ReadPageAsync(AdminRoleQuery query, int offset, CancellationToken cancellationToken) =>
        Project(Filter(query).OrderBy(user => user.FullName).ThenBy(user => user.Id).Skip(offset).Take(20)).ToListAsync(cancellationToken);
    public Task<AdminRoleAccountViewModel?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Project(context.ApplicationUsers.AsNoTracking().Where(user => user.Id == id)).FirstOrDefaultAsync(cancellationToken);
    public async Task<IDbContextTransaction> BeginChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            // The transaction-owned lock serializes role mutations across application instances.
            await context.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = 'CampusX.RoleManagement',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51000, 'Role management is busy. Please retry.', 1;
                """, cancellationToken);
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
    public Task<int> CountAdminsAsync(CancellationToken cancellationToken) =>
        context.ApplicationUsers.CountAsync(user => user.Role == UserRole.Admin, cancellationToken);
    public async Task<bool> ChangeAsync(Guid id, UserRole expected, UserRole role, CancellationToken cancellationToken) =>
        await context.ApplicationUsers.Where(user => user.Id == id && user.Role == expected)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.Role, role), cancellationToken) == 1;
}
