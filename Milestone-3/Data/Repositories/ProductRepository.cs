using System.Linq.Expressions;
using CampusX.Data.DbContexts;
using CampusX.Models;
using CampusX.ViewModel;
using CampusX.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusX.Data.Repositories;

public sealed class ProductRepository(CampusXDbContext context) : IProductRepository
{
    private IQueryable<Product> AdminQuery(AdminProductQuery query)
    {
        var products = context.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
            products = products.Where(product => product.Name.Contains(query.Search.Trim()));
        if (query.CategoryId.HasValue)
            products = products.Where(product => product.CategoryId == query.CategoryId);
        if (query.SellerId.HasValue)
            products = products.Where(product => product.SellerId == query.SellerId);
        if (query.Status == AdminProductStatus.Removed)
            products = products.Where(product => product.IsDeleted);
        else if (query.Status != AdminProductStatus.All)
        {
            var status = query.Status == AdminProductStatus.Sold ? ProductStatus.Sold : ProductStatus.Available;
            products = products.Where(product => !product.IsDeleted && product.Status == status);
        }
        return products;
    }

    private static IQueryable<AdminProductViewModel> AdminProjection(IQueryable<Product> products) =>
        products.Select(product => new AdminProductViewModel
        {
            Id = product.Id, Name = product.Name, Description = product.Description,
            ImageUrl = product.ImageUrl, Price = product.Price, Category = product.Category.Name,
            Seller = product.Seller.FullName, Status = product.Status, IsDeleted = product.IsDeleted,
            CreatedAt = product.CreatedAt
        });

    public Task<int> CountAdminAsync(AdminProductQuery query, CancellationToken cancellationToken) =>
        AdminQuery(query).CountAsync(cancellationToken);

    public Task<List<AdminProductViewModel>> ReadAdminAsync(AdminProductQuery query, int offset, int pageSize,
        CancellationToken cancellationToken)
    {
        var products = AdminQuery(query);
        var sorted = query.Sort switch
        {
            AdminProductSort.Oldest => products.OrderBy(product => product.CreatedAt),
            AdminProductSort.PriceAscending => products.OrderBy(product => product.Price),
            AdminProductSort.PriceDescending => products.OrderByDescending(product => product.Price),
            _ => products.OrderByDescending(product => product.CreatedAt)
        };
        return AdminProjection(sorted.ThenBy(product => product.Id).Skip(offset).Take(pageSize)).ToListAsync(cancellationToken);
    }

    public Task<AdminProductViewModel?> ReadAdminDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        AdminProjection(context.Products.AsNoTracking().Where(product => product.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

    public List<Product> ReadCatalog(IReadOnlyList<Expression<Func<Product, bool>>> filters,
        Func<IQueryable<Product>, IOrderedQueryable<Product>> order)
    {
        IQueryable<Product> query = context.Products.AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Seller);

        foreach (var filter in filters)
            query = query.Where(filter);

        return order(query).ToList();
    }

    public Product? ReadDetails(Expression<Func<Product, bool>> matches) =>
        context.Products.AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Seller)
            .FirstOrDefault(matches);

    public List<Product> ReadSellerListings(Expression<Func<Product, bool>> matches,
        Expression<Func<Product, DateTime>> newestFirst) =>
        context.Products.AsNoTracking()
            .Include(product => product.Category)
            .Where(matches)
            .OrderByDescending(newestFirst)
            .ToList();

    public Product? Find(Guid id) => context.Products.Find(id);

    public async Task<Product?> FindAsync(Guid id) => await context.Products.FindAsync(id);

    public Task<Product?> FindWithCategoryAsync(Guid id) =>
        context.Products.Include(product => product.Category)
            .FirstOrDefaultAsync(product => product.Id == id);

    public void Add(Product product) => context.Products.Add(product);

    public void Remove(Product product) => context.Products.Remove(product);

    public void SaveChanges() => context.SaveChanges();

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}
