using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Security.Claims;
using CampusX.Models;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Admin)]
[Route("Admin/Students")]
public sealed class AdminStudentsController(AdminStudentBL students, ApplicationUserBL accounts,
    ILogger<AdminStudentsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminStudentQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(new AdminStudentDirectoryViewModel { Query = query });
        }

        return View(await students.GetDirectoryAsync(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int listingsPage = 1)
    {
        if (!ModelState.IsValid)
            return BadRequest("Choose a valid listings page.");

        var student = await students.GetDetailsAsync(id, listingsPage, cancellationToken);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost("{id:guid}/block")]
    [ValidateAntiForgeryToken]
    public IActionResult Block([FromRoute] Guid id) => ChangeBlockStatus(id, blocked: true);

    [HttpPost("{id:guid}/unblock")]
    [ValidateAntiForgeryToken]
    public IActionResult Unblock([FromRoute] Guid id) => ChangeBlockStatus(id, blocked: false);

    private IActionResult ChangeBlockStatus(Guid id, bool blocked)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
            return Forbid();

        try
        {
            accounts.SetBlocked(adminId, id, blocked);
            TempData["StudentStatusMessage"] = blocked ? "Student account blocked." : "Student account unblocked.";
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (DbException exception)
        {
            logger.LogWarning(exception, "Could not update student access.");
            TempData["StudentStatusError"] = "The update could not be confirmed. Check the current status and try again.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
