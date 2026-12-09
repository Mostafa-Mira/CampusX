using CampusX.Enums;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusX.Controllers;

public partial class AccountController
{
    [Authorize(Policy = MarketplaceAccessPolicies.Student), HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var user = await _userManager.GetUserAsync(User);
        return user is { Role: UserRole.Student, IsBlocked: false }
            ? View(new EditProfileViewModel { FullName = user.FullName })
            : DeniedVerification();
    }

    [Authorize(Policy = MarketplaceAccessPolicies.Student), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(EditProfileViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _applicationUserBL.UpdateProfileNameAsync(CurrentUserId, model.FullName, cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return DeniedVerification();
        }
        catch (ArgumentException)
        {
            ModelState.AddModelError(nameof(model.FullName), "Enter a name of up to 100 characters.");
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is not { Role: UserRole.Student, IsBlocked: false })
            return DeniedVerification();

        await _signInManager.RefreshSignInAsync(user);
        TempData["AccountMessage"] = "Your profile was updated.";
        return RedirectToAction(nameof(Settings));
    }
}
