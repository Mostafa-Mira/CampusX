using System.Security.Claims;
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Student)]
[Route("Reports/{type}/{id:guid}")]
public sealed class ReportsController(ReportBL reports) : Controller
{
    private Guid Actor => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
    [HttpGet]
    public async Task<IActionResult> Create(ReportTargetType type, Guid id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return NotFound();
        var model = await reports.PrepareAsync(Actor, type, id, new(), cancellationToken);
        return model is null ? NotFound() : View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] ReportTargetType type, [FromRoute] Guid id,
        SubmitReportViewModel input, CancellationToken cancellationToken)
    {
        var model = await reports.PrepareAsync(Actor, type, id, input, cancellationToken);
        if (model is null) return NotFound();
        if (ModelState.IsValid)
        {
            try
            {
                if (type == ReportTargetType.Product) reports.AddForProduct(Actor, id, input.Reason);
                else reports.AddForUser(Actor, id, input.Reason);
                TempData["ReportSubmitted"] = "Report submitted for Admin review.";
                return RedirectToAction(nameof(Create), new { type, id });
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (InvalidOperationException) { return NotFound(); }
            catch (ArgumentException) { ModelState.AddModelError(nameof(input.Reason), "Enter a reason for the report."); }
            catch (DbUpdateException) { ModelState.AddModelError("", "The report could not be submitted. Please try again."); }
        }
        return View(model);
    }
}
