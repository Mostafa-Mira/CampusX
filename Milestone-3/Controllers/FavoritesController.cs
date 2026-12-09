using System.Security.Claims;
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Student)]
[Route("favorites")]
public sealed class FavoritesController(ProductBL products) : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        if (!TryGetStudentId(out var studentId))
            return Forbid();

        try
        {
            return View(products.GetFavorites(studentId)
                .Select(product => ProductCardViewModel.FromProduct(product, showFavorites: true)).ToList());
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Set([FromRoute] Guid id, bool? save, string? returnUrl, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId))
            return Forbid();
        if (!ModelState.IsValid || save is null)
            return BadRequest();

        try
        {
            await products.SetFavoriteAsync(studentId, id, save.Value, cancellationToken);
            TempData["FavoriteSuccess"] = save.Value ? "Saved to Favorites." : "Removed from Favorites.";
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException)
        {
            TempData["FavoriteError"] = "This product is no longer available to save.";
            return RedirectToAction(nameof(Index));
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out studentId);
}
