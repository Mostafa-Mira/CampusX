using CampusX.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Admin)]
public class DashboardController : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(AdminController.Index), "Admin");
}
