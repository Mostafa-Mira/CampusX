using CampusX.Data.Repositories;
using CampusX.Enums;
using CampusX.ViewModel;

namespace CampusX.Models;

public sealed class AdminRoleBL(IAdminRoleRepository accounts)
{
    public async Task<AdminRoleDirectoryViewModel> GetDirectoryAsync(AdminRoleQuery query, Guid actorId,
        CancellationToken cancellationToken)
    {
        var total = await accounts.CountAsync(query, cancellationToken);
        var pages = Math.Max(1, (int)Math.Ceiling(total / 20d));
        var page = Math.Clamp(query.PageNumber, 1, pages);
        return new(query, await accounts.ReadPageAsync(query, (page - 1) * 20, cancellationToken), total, page, pages, actorId);
    }
    public Task<AdminRoleAccountViewModel?> FindAsync(Guid id, CancellationToken cancellationToken) => accounts.FindAsync(id, cancellationToken);
    public async Task ChangeAsync(Guid actorId, Guid targetId, UserRole expected, CancellationToken cancellationToken)
    {
        await using var transaction = await accounts.BeginChangeAsync(cancellationToken);
        var actor = await accounts.FindAsync(actorId, cancellationToken);
        if (actor is not { Role: UserRole.Admin, Eligible: true })
            throw new UnauthorizedAccessException();
        if (actorId == targetId)
            throw new InvalidOperationException("You cannot change your own role.");
        var target = await accounts.FindAsync(targetId, cancellationToken) ?? throw new KeyNotFoundException();
        if (!Enum.IsDefined(expected) || target.Role != expected)
            throw new InvalidOperationException("The account role changed. Review the current role and try again.");
        if (expected == UserRole.Student && !target.Eligible)
            throw new InvalidOperationException("Promotion requires an unblocked, university-verified student account.");
        if (expected == UserRole.Admin && await accounts.CountAdminsAsync(cancellationToken) <= 1)
            throw new InvalidOperationException("The last Admin cannot be demoted.");
        var next = expected == UserRole.Student ? UserRole.Admin : UserRole.Student;
        if (!await accounts.ChangeAsync(targetId, expected, next, cancellationToken))
            throw new InvalidOperationException("The account changed. Review its current role.");
        await transaction.CommitAsync(cancellationToken);
    }
}
