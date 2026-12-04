using CampusX.Data.Repositories;
using CampusX.ViewModel;

namespace CampusX.Models;

public sealed class AdminStudentBL(IAdminStudentRepository students)
{
    private const int PageSize = 20;
    private const int ListingsPageSize = 10;

    public async Task<AdminStudentDirectoryViewModel> GetDirectoryAsync(AdminStudentQuery query,
        CancellationToken cancellationToken)
    {
        var total = await students.CountAsync(query, cancellationToken);
        var pageCount = CountPages(total, PageSize);
        var pageNumber = Math.Clamp(query.PageNumber, 1, pageCount);
        return new AdminStudentDirectoryViewModel
        {
            Query = query,
            Total = total,
            PageCount = pageCount,
            PageNumber = pageNumber,
            Students = total == 0 ? [] : await students.ReadPageAsync(query, (pageNumber - 1) * PageSize, PageSize,
                cancellationToken)
        };
    }

    public async Task<AdminStudentDetailsViewModel?> GetDetailsAsync(Guid id, int listingsPage,
        CancellationToken cancellationToken)
    {
        var student = await students.FindAsync(id, cancellationToken);
        if (student is null)
            return null;

        var pageCount = CountPages(student.ProductCount, ListingsPageSize);
        var pageNumber = Math.Clamp(listingsPage, 1, pageCount);
        var listings = student.ProductCount == 0 ? [] : await students.ReadListingsAsync(id,
            (pageNumber - 1) * ListingsPageSize, ListingsPageSize, cancellationToken);
        return new AdminStudentDetailsViewModel(student, listings, pageNumber, pageCount);
    }

    private static int CountPages(int total, int pageSize) => Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
}
