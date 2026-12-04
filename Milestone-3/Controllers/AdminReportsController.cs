using System.Security.Claims;
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Admin)]
[Route("Admin/Reports")]
public sealed class AdminReportsController(ReportBL reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ReportQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest("Choose a valid report status and positive page number.");
        return View(await reports.GetDirectoryAsync(query, cancellationToken));
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var model = await reports.GetDetailsAsync(id, cancellationToken);
        return model is null ? NotFound() : View(model);
    }
    [HttpPost("{id:guid}/review")]
    [ValidateAntiForgeryToken]
    public IActionResult Review([FromRoute] Guid id)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId)) return Forbid();
        try { reports.Handle(adminId, id); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException) { return NotFound(); }
        TempData["ReportReviewed"] = "Report marked as reviewed.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
