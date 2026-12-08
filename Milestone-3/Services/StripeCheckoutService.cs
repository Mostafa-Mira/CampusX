using CampusX.Enums;
using Stripe;
using Stripe.Checkout;

namespace CampusX.Services;

public sealed class StripeCheckoutService(IConfiguration configuration)
{
    private StripeClient CreateClient()
    {
        var secretKey = configuration["Stripe:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
            throw new InvalidOperationException("Stripe is not configured.");

        return new StripeClient(secretKey);
    }

    public async Task<string> CreateCreditsCheckoutAsync(Guid buyerId, PromotionPackage package, int credits,
        decimal amount, string siteName, string successUrl, string cancelUrl, CancellationToken cancellationToken)
    {
        if (buyerId == Guid.Empty || credits <= 0 || amount <= 0 || string.IsNullOrWhiteSpace(siteName))
            throw new InvalidOperationException("The checkout details are invalid.");

        var amountInMinorUnits = checked((long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero));
        var session = await new SessionService(CreateClient()).CreateAsync(new SessionCreateOptions
        {
            Mode = "payment",
            AllowedPaymentMethodTypes = ["card"],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            ClientReferenceId = buyerId.ToString(),
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "egp",
                        UnitAmount = amountInMinorUnits,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"{siteName} {package} promotion credits",
                            Description = $"One-time package with {credits} promotion credits"
                        }
                    }
                }
            ],
            Metadata = new Dictionary<string, string>
            {
                ["buyer_id"] = buyerId.ToString(),
                ["package"] = ((int)package).ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["credits"] = credits.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["amount"] = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
            }
        }, cancellationToken: cancellationToken);

        return session.Url;
    }

    public Task<Session> GetSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || sessionId.Length > 128 || !sessionId.StartsWith("cs_", StringComparison.Ordinal))
            throw new InvalidOperationException("The Stripe session is invalid.");

        return new SessionService(CreateClient()).GetAsync(sessionId, cancellationToken: cancellationToken);
    }
}
