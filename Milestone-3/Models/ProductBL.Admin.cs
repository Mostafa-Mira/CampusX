using CampusX.ViewModel;

namespace CampusX.Models;

public partial class ProductBL
{
    public async Task<AdminProductDirectoryViewModel> GetAdminDirectoryAsync(AdminProductQuery query,
        CancellationToken cancellationToken)
    {
        var total = await _products.CountAdminAsync(query, cancellationToken);
        var pages = Math.Max(1, (int)Math.Ceiling(total / 20d));
        var page = Math.Clamp(query.PageNumber, 1, pages);
        var products = await _products.ReadAdminAsync(query, (page - 1) * 20, 20, cancellationToken);
        return new(query, products, _categories.ListByName(), total, page, pages);
    }

    public Task<AdminProductViewModel?> GetAdminDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        _products.ReadAdminDetailsAsync(id, cancellationToken);
}
