using System.Security.Claims;
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Admin)]
[Route("Admin/Products")]
public sealed class AdminProductsController(ProductBL products) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminProductQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest("Choose valid product filters and a positive page number.");
        return View(await products.GetAdminDirectoryAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var product = await products.GetAdminDetailsAsync(id, cancellationToken);
        return product is null ? NotFound() : View(product);
    }

    [HttpPost("{id:guid}/remove")]
    [ValidateAntiForgeryToken]
    public IActionResult Remove([FromRoute] Guid id)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
            return Forbid();
        try
        {
            products.RemoveByAdmin(adminId, id);
            TempData["ProductModerationMessage"] = "Listing removed from the marketplace.";
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ProductModerationMessage"] = "The listing changed during removal. Review its current state.";
        }
        catch (InvalidOperationException) { return NotFound(); }
        return RedirectToAction(nameof(Details), new { id });
    }
}
