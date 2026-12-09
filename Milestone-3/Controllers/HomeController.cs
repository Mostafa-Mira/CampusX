
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using CampusX.Enums;

namespace CampusX.Controllers;

public class HomeController : Controller
{
    private readonly ProductBL _productBL;
    private readonly IWebHostEnvironment _environment;
    private readonly CategoryBL _categoryBL;
    private readonly IAuthorizationService _authorization;

    public HomeController(ProductBL productBL, IWebHostEnvironment environment, CategoryBL categoryBL,
        IAuthorizationService authorization)
    {
        _productBL = productBL;
        _environment = environment;
        _categoryBL = categoryBL;
        _authorization = authorization;
    }

    public async Task<IActionResult> Index(string? searchTerm, Guid? categoryId,
        decimal? minPrice, decimal? maxPrice, string? sortBy, string? university, ProductCondition? condition)
    {
        HomeIndexViewModel homeVM = new()
        {
            Heading = "Browse Products",
            Description = "Buy and sell products with students."
        };

        homeVM.SearchTerm = searchTerm;
        homeVM.CategoryId = categoryId;
        homeVM.University = university;
        homeVM.Condition = condition;
        homeVM.MinPrice = minPrice;
        homeVM.MaxPrice = maxPrice;
        homeVM.SortBy = string.IsNullOrEmpty(sortBy) ? "newest" : sortBy;
        homeVM.Categories = _categoryBL.GetAll();

        if (!ModelState.IsValid)
        {
            homeVM.ErrorMessage = "Choose valid filters and try again.";
        }
        else
        {
            var favoriteUserId = await GetFavoriteUserIdAsync();
            try
            {
                var products = _productBL.GetAvailable(searchTerm, categoryId, minPrice, maxPrice, homeVM.SortBy,
                    university, condition, favoriteUserId);
                homeVM.Products = products.Select(product =>
                    ProductCardViewModel.FromProduct(product, favoriteUserId.HasValue)).ToList();
            }
            catch (ArgumentException exception)
            {
                homeVM.ErrorMessage = exception.Message;
            }
        }

        return View("Index", homeVM);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var favoriteUserId = await GetFavoriteUserIdAsync();
        Product? product = _productBL.GetById(id, favoriteUserId);

        if (product is null)
            return NotFound();

        var isDevelopment = _environment.IsDevelopment();
        var canEdit = (await _authorization.AuthorizeAsync(User, product, MarketplaceAccessPolicies.ProductOwner)).Succeeded &&
            favoriteUserId.HasValue;
        var canModerate = isDevelopment &&
            (await _authorization.AuthorizeAsync(User, MarketplaceAccessPolicies.Admin)).Succeeded;

        ProductDetailsViewModel detailsVM = new()
        {
            Id = product.Id,
            SellerId = product.SellerId,
            CanEdit = canEdit,
            CanModerate = canModerate,
            CanRemove = canModerate || canEdit,
            CanFavorite = favoriteUserId.HasValue &&
                (product.Status == ProductStatus.Available || product.Favorites.Count > 0),
            IsFavorite = product.Favorites.Count > 0,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            CategoryName = product.Category?.Name ?? "Uncategorized",
            College = product.College,
            PhoneNumber = product.PhoneNumber,
            Status = product.Status,
            Condition = product.Condition,
            SellerName = product.Seller?.FullName ?? "Seller information unavailable",
            SellerCollegeName = product.Seller?.CollegeName,
            SellerEmail = product.Seller?.Email,
            SellerPhoneNumber = product.Seller?.PhoneNumber
        };

        return View(detailsVM);
    }

    private async Task<Guid?> GetFavoriteUserIdAsync() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
        (await _authorization.AuthorizeAsync(User, MarketplaceAccessPolicies.Student)).Succeeded
            ? id : null;

    [AllowAnonymous]
    public IActionResult Error() => View();
}

