using System.Linq.Expressions;
using CampusX.Models;

namespace CampusX.Data.Repositories;

public interface IProductRepository
{
    Task<int> CountAdminAsync(CampusX.ViewModel.AdminProductQuery query, CancellationToken cancellationToken);
    Task<List<CampusX.ViewModel.AdminProductViewModel>> ReadAdminAsync(CampusX.ViewModel.AdminProductQuery query,
        int offset, int pageSize, CancellationToken cancellationToken);
    Task<CampusX.ViewModel.AdminProductViewModel?> ReadAdminDetailsAsync(Guid id, CancellationToken cancellationToken);
    List<Product> ReadCatalog(IReadOnlyList<Expression<Func<Product, bool>>> filters,
        Func<IQueryable<Product>, IOrderedQueryable<Product>> order, Guid? favoriteUserId = null);

    Product? ReadDetails(Expression<Func<Product, bool>> matches, Guid? favoriteUserId = null);

    List<Product> ReadSellerListings(Expression<Func<Product, bool>> matches,
        Expression<Func<Product, DateTime>> newestFirst);

    Product? Find(Guid id);
    Task<Product?> FindAsync(Guid id);
    Task<Product?> FindWithCategoryAsync(Guid id);

    void Add(Product product);
    Task AddFavoriteAsync(Guid userId, Guid productId, CancellationToken cancellationToken);
    Task RemoveFavoriteAsync(Guid userId, Guid productId, CancellationToken cancellationToken);
    void SaveChanges();
    Task SaveChangesAsync();
}
