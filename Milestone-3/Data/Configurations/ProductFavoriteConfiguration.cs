using CampusX.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusX.Data.Configurations;

public sealed class ProductFavoriteConfiguration : IEntityTypeConfiguration<ProductFavorite>
{
    public void Configure(EntityTypeBuilder<ProductFavorite> builder)
    {
        builder.ToTable("ProductFavorites");
        builder.HasKey(favorite => new { favorite.UserId, favorite.ProductId });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(favorite => favorite.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Product>().WithMany(product => product.Favorites).HasForeignKey(favorite => favorite.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
