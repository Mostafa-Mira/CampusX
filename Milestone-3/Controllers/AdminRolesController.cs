using System.Data.Common;
using System.Security.Claims;
using CampusX.Enums;
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Admin)]
[Route("Admin/Roles")]
public sealed class AdminRolesController(AdminRoleBL roles) : Controller
{
    private Guid ActorId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminRoleQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest("Enter a valid search and page number.");
        return View(await roles.GetDirectoryAsync(query, ActorId, cancellationToken));
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var account = await roles.FindAsync(id, cancellationToken);
        return account is null ? NotFound() : View(account);
    }
    [HttpPost("{id:guid}/change")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Change([FromRoute] Guid id, [FromForm] UserRole expectedRole, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !Request.HasFormContentType || !Request.Form.ContainsKey("expectedRole")) return BadRequest();
        try
        {
            await roles.ChangeAsync(ActorId, id, expectedRole, cancellationToken);
            TempData["RoleMessage"] = "Account role updated.";
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException exception) { TempData["RoleError"] = exception.Message; }
        catch (DbException) { TempData["RoleError"] = "The role update could not be confirmed. Check the current role and try again."; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
