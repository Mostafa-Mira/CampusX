using System.ComponentModel.DataAnnotations;
using CampusX.Models;

namespace CampusX.ViewModel;

public enum AdminProductStatus { All, Available, Sold, Removed }
public enum AdminProductSort { Newest, Oldest, PriceAscending, PriceDescending }
public sealed class AdminProductQuery
{
    [StringLength(256)] public string? Search { get; set; }
    public AdminProductStatus Status { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? SellerId { get; set; }
    public AdminProductSort Sort { get; set; }
    [Range(1, int.MaxValue)] public int PageNumber { get; set; } = 1;
}

public sealed class AdminProductViewModel
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string ImageUrl { get; init; } = "";
    public decimal Price { get; init; }
    public string Category { get; init; } = "";
    public string Seller { get; init; } = "";
    public bool IsDeleted { get; init; }
    public Enums.ProductStatus Status { get; init; }
    public string DisplayStatus => IsDeleted ? "Removed" : Status.ToString();
    public DateTime CreatedAt { get; init; }
}

public sealed record AdminProductDirectoryViewModel(AdminProductQuery Query,
    IReadOnlyList<AdminProductViewModel> Products, IReadOnlyList<Category> Categories,
    int Total, int PageNumber, int PageCount);
