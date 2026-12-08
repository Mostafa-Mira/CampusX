using CampusX.Data.DbContexts;
using CampusX.Enums;
using CampusX.Options;
using CampusX.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Data.SqlClient;
using System.Data;

namespace CampusX.Models;

public sealed record CommissionQuote(decimal SalePrice, decimal CommissionAmount, decimal SellerProceeds);
public sealed record RevenueProductSummary(Guid Id, string Name, decimal Price, DateTime? PromotionExpiresAt);
public sealed record PromotionPackageDetails(int Credits, decimal Amount);

public class RevenueBL
{
    private readonly CampusXDbContext _context;
    private readonly IPaymentProvider _paymentProvider;
    private readonly RevenueOptions _options;
    private readonly DevelopmentTesterAccess _testerAccess;

    public RevenueBL(CampusXDbContext context, IPaymentProvider paymentProvider, IOptions<RevenueOptions> options,
        DevelopmentTesterAccess testerAccess)
    {
        _context = context;
        _paymentProvider = paymentProvider;
        _options = options.Value;
        _testerAccess = testerAccess;
    }

    public int GetAvailableCredits(Guid buyerId)
    {
        ApplicationUserBL.RequireEligibleRole(_context, buyerId, UserRole.Student, _testerAccess);
        return GetAvailableCreditsCore(buyerId);
    }

    public PromotionCreditPurchase PurchaseCredits(Guid buyerId, PromotionPackage package)
    {
        ApplicationUserBL.RequireEligibleRole(_context, buyerId, UserRole.Student, _testerAccess);
        var (credits, amount) = GetPackage(package);
        var payment = _paymentProvider.Charge(buyerId, amount, $"CampusX {package} promotion package");
        if (!payment.IsApproved)
            throw new InvalidOperationException("The promotion package payment was not approved.");

        var purchase = new PromotionCreditPurchase
        {
            BuyerId = buyerId,
            Package = package,
            CreditsPurchased = credits,
            Amount = amount,
            ProviderReference = payment.Reference
        };
        _context.PromotionCreditPurchases.Add(purchase);
        _context.SaveChanges();
        return purchase;
    }

    public PromotionPackageDetails GetPackagePurchaseDetails(Guid buyerId, PromotionPackage package)
    {
        ApplicationUserBL.RequireEligibleRole(_context, buyerId, UserRole.Student, _testerAccess);
        var (credits, amount) = GetPackage(package);
        return new PromotionPackageDetails(credits, amount);
    }

    public PromotionCreditPurchase RecordPaidStripePurchase(string sessionId,
        IReadOnlyDictionary<string, string> metadata, long? amountTotal, string currency, string paymentStatus)
    {
        if (metadata is null || string.IsNullOrWhiteSpace(sessionId) || sessionId.Length > 128 ||
            !sessionId.StartsWith("cs_", StringComparison.Ordinal) ||
            paymentStatus != "paid" || !string.Equals(currency, "egp", StringComparison.OrdinalIgnoreCase) ||
            amountTotal is null || !metadata.TryGetValue("buyer_id", out var buyerText) ||
            !Guid.TryParse(buyerText, out var buyerId) ||
            !metadata.TryGetValue("package", out var packageText) ||
            !int.TryParse(packageText, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var packageValue) ||
            !Enum.IsDefined(typeof(PromotionPackage), packageValue))
            throw new InvalidOperationException("The Stripe payment details could not be verified.");

        var package = (PromotionPackage)packageValue;
        if (!_context.Users.Any(user => user.Id == buyerId))
            throw new InvalidOperationException("The Stripe payment account could not be verified.");
        var (credits, amount) = GetPackage(package);
        var expectedMinorUnits = checked((long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero));
        if (amountTotal.Value != expectedMinorUnits ||
            !metadata.TryGetValue("credits", out var creditsText) || creditsText != credits.ToString(
                System.Globalization.CultureInfo.InvariantCulture) ||
            !metadata.TryGetValue("amount", out var amountText) || amountText != amount.ToString("0.00",
                System.Globalization.CultureInfo.InvariantCulture))
            throw new InvalidOperationException("The Stripe payment amount does not match the selected package.");

        using var transaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);
        var lockResult = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var resourceParameter = new SqlParameter("@resource", $"CampusX.Stripe.{sessionId}");
        _context.Database.ExecuteSqlRaw(
            "EXEC @result = sys.sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000",
            lockResult, resourceParameter);
        if (lockResult.Value is not int result || result < 0)
            throw new InvalidOperationException("The payment is being processed. Stripe can retry the notification.");

        var existing = _context.PromotionCreditPurchases.SingleOrDefault(purchase => purchase.ProviderReference == sessionId);
        if (existing is not null)
        {
            transaction.Commit();
            return existing;
        }

        var purchase = new PromotionCreditPurchase
        {
            BuyerId = buyerId,
            Package = package,
            CreditsPurchased = credits,
            Amount = amount,
            ProviderReference = sessionId
        };
        _context.PromotionCreditPurchases.Add(purchase);
        _context.SaveChanges();
        transaction.Commit();
        return purchase;
    }

    public ProductPromotion ActivatePromotion(Guid ownerId, Guid productId)
    {
        if (_options.PromotionDurationDays <= 0)
            throw new InvalidOperationException("Promotion duration must be configured as a positive number of days.");

        using var transaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);
        ApplicationUserBL.RequireEligibleRole(_context, ownerId, UserRole.Student, _testerAccess);

        var product = _context.Products.SingleOrDefault(product => product.Id == productId && !product.IsDeleted)
            ?? throw new KeyNotFoundException("Product not found.");
        if (product.SellerId != ownerId)
            throw new UnauthorizedAccessException("Only the owner can promote this product.");
        if (product.Status != ProductStatus.Available)
            throw new InvalidOperationException("Only available products can be promoted.");

        var now = DateTime.UtcNow;
        if (_context.ProductPromotions.Any(promotion => promotion.ProductId == productId && promotion.ExpiresAt > now))
            throw new InvalidOperationException("This product already has an active promotion.");
        if (GetAvailableCreditsCore(ownerId) < 1)
            throw new InvalidOperationException("Purchase promotion credits before promoting a product.");

        var promotion = new ProductPromotion
        {
            ProductId = productId,
            ActivatedAt = now,
            ExpiresAt = now.AddDays(_options.PromotionDurationDays)
        };
        _context.ProductPromotions.Add(promotion);
        _context.SaveChanges();
        transaction.Commit();
        return promotion;
    }


    public List<RevenueProductSummary> GetOwnedAvailableProducts(Guid ownerId)
    {
        ApplicationUserBL.RequireEligibleRole(_context, ownerId, UserRole.Student, _testerAccess);
        var now = DateTime.UtcNow;
        return _context.Products.AsNoTracking()
            .Where(product => product.SellerId == ownerId && !product.IsDeleted && product.Status == ProductStatus.Available)
            .OrderByDescending(product => product.CreatedAt)
            .Select(product => new RevenueProductSummary(
                product.Id,
                product.Name,
                product.Price,
                product.Promotions.Where(promotion => promotion.ExpiresAt > now)
                    .OrderByDescending(promotion => promotion.ActivatedAt)
                    .Select(promotion => (DateTime?)promotion.ExpiresAt)
                    .FirstOrDefault()))
            .ToList();
    }    public CommissionQuote CalculateCommission(decimal completedSalePrice)
    {
        if (completedSalePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(completedSalePrice));
        if (_options.CommissionRatePercent < 0 || _options.CommissionRatePercent > 100)
            throw new InvalidOperationException("Commission rate must be between 0 and 100.");

        var commission = Math.Round(completedSalePrice * _options.CommissionRatePercent / 100m, 2, MidpointRounding.AwayFromZero);
        return new CommissionQuote(completedSalePrice, commission, completedSalePrice - commission);
    }

    private int GetAvailableCreditsCore(Guid buyerId)
    {
        var purchased = _context.PromotionCreditPurchases
            .Where(purchase => purchase.BuyerId == buyerId)
            .Select(purchase => (int?)purchase.CreditsPurchased)
            .Sum() ?? 0;
        var spent = _context.ProductPromotions
            .Count(promotion => promotion.Product.SellerId == buyerId);
        return purchased - spent;
    }

    private (int Credits, decimal Amount) GetPackage(PromotionPackage package) => package switch
    {
        PromotionPackage.Basic => ((int)PromotionPackage.Basic, _options.BasicPackagePrice),
        PromotionPackage.Standard => ((int)PromotionPackage.Standard, _options.StandardPackagePrice),
        PromotionPackage.Premium => ((int)PromotionPackage.Premium, _options.PremiumPackagePrice),
        _ => throw new ArgumentOutOfRangeException(nameof(package))
    };

}
