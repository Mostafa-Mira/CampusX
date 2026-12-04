using CampusX.Data.DbContexts;
using CampusX.Enums;
using CampusX.Models;
using CampusX.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace CampusX.Data.Repositories;

public sealed class AdminStudentRepository(CampusXDbContext context) : IAdminStudentRepository
{
    private const string OrdinalCollation = "Latin1_General_100_BIN2";
    private static readonly string[] ApprovedDomains = StudentUniversities.Registry.SelectMany(entry => entry.Domains).ToArray();

    public Task<int> CountAsync(AdminStudentQuery query, CancellationToken cancellationToken) =>
        Filter(query).CountAsync(cancellationToken);

    public Task<List<AdminStudentViewModel>> ReadPageAsync(AdminStudentQuery query, int offset, int pageSize,
        CancellationToken cancellationToken)
    {
        var students = Filter(query);
        var ordered = query.Sort switch
        {
            AdminStudentSort.NameAscending => students.OrderBy(student => student.FullName),
            AdminStudentSort.NameDescending => students.OrderByDescending(student => student.FullName),
            AdminStudentSort.Oldest => students.OrderBy(student => student.CreatedAt),
            _ => students.OrderByDescending(student => student.CreatedAt)
        };
        return ordered.ThenBy(student => student.Id).Skip(offset).Take(pageSize).ToListAsync(cancellationToken);
    }

    public Task<AdminStudentViewModel?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Students().FirstOrDefaultAsync(student => student.Id == id, cancellationToken);

    public Task<List<AdminStudentListingViewModel>> ReadListingsAsync(Guid studentId, int offset, int pageSize,
        CancellationToken cancellationToken) =>
        context.Products.AsNoTracking()
            .Where(product => product.SellerId == studentId && product.Seller.Role == UserRole.Student && !product.IsDeleted)
            .OrderByDescending(product => product.CreatedAt).ThenBy(product => product.Id)
            .Skip(offset).Take(pageSize)
            .Select(product => new AdminStudentListingViewModel(product.Id, product.Name, product.Status))
            .ToListAsync(cancellationToken);

    private IQueryable<AdminStudentViewModel> Filter(AdminStudentQuery query)
    {
        var students = Students();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            students = students.Where(student =>
                student.FullName.Contains(search) || (student.Email != null && student.Email.Contains(search)));
        }
        if (query.AccountStatus != AdminStudentAccountFilter.All)
        {
            var isBlocked = query.AccountStatus == AdminStudentAccountFilter.Blocked;
            students = students.Where(student => student.IsBlocked == isBlocked);
        }
        if (query.Verification != AdminStudentVerificationFilter.All)
        {
            var isVerified = query.Verification == AdminStudentVerificationFilter.Verified;
            students = students.Where(student => student.IsUniversityVerified == isVerified);
        }
        return students;
    }

    private IQueryable<AdminStudentViewModel> Students() =>
        context.ApplicationUsers.AsNoTracking()
            .Where(user => user.Role == UserRole.Student)
            .Select(user => new AdminStudentViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                UniversityChoice = context.UserClaims
                    .Where(claim => claim.UserId == user.Id && claim.ClaimType == StudentUniversities.ClaimType)
                    .OrderBy(claim => claim.Id)
                    .Select(claim => claim.ClaimValue)
                    .FirstOrDefault(),
                // Confirmation is written only by the validated OTP path. Compare the saved binding
                // and its exact domain in SQL so filters remain server-side.
                IsUniversityVerified = user.UniversityEmailConfirmed &&
                    user.UniversityEmail != null && user.VerifiedUniversityEmail != null &&
                    user.VerifiedUniversityEmail.IndexOf("@") > 0 &&
                    ApprovedDomains.Contains(EF.Functions.Collate(user.VerifiedUniversityEmail.Substring(user.VerifiedUniversityEmail.IndexOf("@") + 1), OrdinalCollation)) &&
                    EF.Functions.DataLength(user.UniversityEmail.Trim().ToLower()) == EF.Functions.DataLength(user.VerifiedUniversityEmail) &&
                    EF.Functions.Collate(user.UniversityEmail.Trim().ToLower(), OrdinalCollation) ==
                        EF.Functions.Collate(user.VerifiedUniversityEmail, OrdinalCollation),
                IsBlocked = user.IsBlocked,
                CreatedAt = user.CreatedAt,
                ProductCount = user.Products.Count(product => !product.IsDeleted)
            });
}
