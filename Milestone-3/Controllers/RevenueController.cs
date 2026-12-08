using System.Security.Claims;
using CampusX.Enums;
using CampusX.Models;
using CampusX.Options;
using CampusX.Services;
using CampusX.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CampusX.Controllers;

[Authorize(Policy = MarketplaceAccessPolicies.Marketplace)]
public class RevenueController : Controller
{
    private readonly RevenueBL _revenueBL;
    private readonly RevenueOptions _options;
    private readonly StripeCheckoutService _stripeCheckout;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly IAuthorizationService _authorization;

    public RevenueController(RevenueBL revenueBL, IOptions<RevenueOptions> options,
        StripeCheckoutService stripeCheckout, IConfiguration configuration, IHostEnvironment environment,
        IAuthorizationService authorization)
    {
        _revenueBL = revenueBL;
        _options = options.Value;
        _stripeCheckout = stripeCheckout;
        _configuration = configuration;
        _environment = environment;
        _authorization = authorization;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!TryGetCurrentStudentId(out var studentId))
            return Forbid();

        var isStudent = (await _authorization.AuthorizeAsync(User, MarketplaceAccessPolicies.Student)).Succeeded;
        var isAdmin = (await _authorization.AuthorizeAsync(User, MarketplaceAccessPolicies.Admin)).Succeeded;
        if (!isStudent && !isAdmin)
            return Forbid();

        try
        {
            var viewModel = new RevenueDashboardViewModel
            {
                IsAdminReadOnly = isAdmin && !isStudent,
                AvailableCredits = isStudent ? _revenueBL.GetAvailableCredits(studentId) : 0,
                StripeEnabled = IsStripeConfigured(),
                SimulatedPaymentsEnabled = _environment.IsDevelopment() &&
                    !IsStripeConfigured(),
                CommissionRatePercent = _options.CommissionRatePercent,
                Packages =
                [
                    new() { Package = PromotionPackage.Basic, Credits = (int)PromotionPackage.Basic, Price = _options.BasicPackagePrice },
                    new() { Package = PromotionPackage.Standard, Credits = (int)PromotionPackage.Standard, Price = _options.StandardPackagePrice },
                    new() { Package = PromotionPackage.Premium, Credits = (int)PromotionPackage.Premium, Price = _options.PremiumPackagePrice }
                ],
                Products = isStudent ? _revenueBL.GetOwnedAvailableProducts(studentId)
                    .Select(product => new PromotableProductViewModel
                    {
                        Id = product.Id,
                        Name = product.Name,
                        Price = product.Price,
                        PromotionExpiresAt = product.PromotionExpiresAt
                    }).ToList() : []
            };
            return View(viewModel);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    [Authorize(Policy = MarketplaceAccessPolicies.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Purchase(PromotionPackage package, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentStudentId(out var studentId))
            return Forbid();

        try
        {
            if (!Enum.IsDefined(package))
            {
                TempData["RevenueError"] = "Select a valid credit package.";
                return RedirectToAction(nameof(Index));
            }

            if (IsStripeConfigured())
            {
                var details = _revenueBL.GetPackagePurchaseDetails(studentId, package);
                var origin = _configuration["Stripe:PublicOrigin"]?.TrimEnd('/') ??
                    $"{Request.Scheme}://{Request.Host}";
                var siteName = GetSiteName();
                var checkoutUrl = await _stripeCheckout.CreateCreditsCheckoutAsync(
                    studentId, package, details.Credits, details.Amount, siteName,
                    $"{origin}/Revenue/PaymentSuccess?session_id={{CHECKOUT_SESSION_ID}}",
                    $"{origin}/Revenue/Index?payment=cancelled", cancellationToken);
                return Redirect(checkoutUrl);
            }

            if (!_environment.IsDevelopment())
                throw new InvalidOperationException("Payments are not configured. Please contact the site administrator.");

            var purchase = _revenueBL.PurchaseCredits(studentId, package);
            TempData["RevenueSuccess"] = $"Simulated payment complete. {purchase.CreditsPurchased} credits were added.";
        }
        catch (ArgumentOutOfRangeException)
        {
            TempData["RevenueError"] = "Select a valid credit package.";
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException exception)
        {
            TempData["RevenueError"] = exception.Message;
        }
        catch (Stripe.StripeException)
        {
            TempData["RevenueError"] = "Stripe could not start checkout. Please try again later.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = MarketplaceAccessPolicies.Student)]
    public async Task<IActionResult> PaymentSuccess(string session_id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentStudentId(out var studentId))
            return Forbid();

        try
        {
            var session = await _stripeCheckout.GetSessionAsync(session_id, cancellationToken);
            if (session.PaymentStatus == "paid" &&
                session.Metadata.TryGetValue("buyer_id", out var buyerId) && buyerId == studentId.ToString())
            {
                TempData["RevenueSuccess"] = "Stripe confirmed payment. Your credits will appear once the secure payment notification is processed.";
            }
            else
            {
                TempData["RevenueError"] = "Payment is not confirmed yet. Your credits will appear after Stripe confirms it.";
            }
        }
        catch (Stripe.StripeException)
        {
            TempData["RevenueError"] = "We could not verify the payment yet. Please refresh this page shortly.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["RevenueError"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = MarketplaceAccessPolicies.Student)]
    [ValidateAntiForgeryToken]
    public IActionResult Promote(Guid productId)
    {
        if (!TryGetCurrentStudentId(out var studentId))
            return Forbid();

        try
        {
            var promotion = _revenueBL.ActivatePromotion(studentId, productId);
            TempData["RevenueSuccess"] = $"Promotion activated until {promotion.ExpiresAt.ToLocalTime():dd MMM yyyy}.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException exception)
        {
            TempData["RevenueError"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private bool TryGetCurrentStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out studentId);

    private string GetSiteName()
    {
        if (!string.IsNullOrWhiteSpace(_configuration["Site:Name"]))
            return _configuration["Site:Name"]!.Trim();

        var hostName = Request.Host.Host;
        if (string.IsNullOrWhiteSpace(hostName) || hostName.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            System.Net.IPAddress.TryParse(hostName, out _))
            return HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().ApplicationName;

        var firstLabel = hostName.Split('.', StringSplitOptions.RemoveEmptyEntries)[0];
        return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(firstLabel.Replace('-', ' '));
    }

    private bool IsStripeConfigured() =>
        !string.IsNullOrWhiteSpace(_configuration["Stripe:SecretKey"]) &&
        !string.IsNullOrWhiteSpace(_configuration["Stripe:WebhookSecret"]);
}
