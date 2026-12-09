using CampusX.Enums;
using CampusX.Models;

namespace CampusX.ViewModels
{
    public class ProductCardViewModel
    {
        public Guid Id { get; set; }

        public bool CanFavorite { get; set; }
        public bool IsFavorite { get; set; }
        public bool IsSold { get; set; }
        public ProductCondition? Condition { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string College { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string SellerName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public static ProductCardViewModel FromProduct(Product product, bool showFavorites) => new()
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            CategoryName = product.Category?.Name ?? "Uncategorized",
            College = product.College ?? "General",
            PhoneNumber = product.PhoneNumber,
            ImageUrl = product.ImageUrl,
            Description = product.Description,
            SellerName = product.Seller?.FullName ?? "Campus Student",
            CreatedAt = product.CreatedAt,
            Condition = product.Condition,
            IsSold = product.Status == ProductStatus.Sold,
            CanFavorite = showFavorites,
            IsFavorite = showFavorites && product.Favorites.Count > 0
        };
    }
}
