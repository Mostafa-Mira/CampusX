using CampusX.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;

namespace CampusX.Controllers;

[ApiController]
[AllowAnonymous]
[Route("webhooks/stripe")]
public sealed class StripeWebhookController(RevenueBL revenueBL, IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    [IgnoreAntiforgeryToken]
    [RequestSizeLimit(256 * 1024)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        var webhookSecret = configuration["Stripe:WebhookSecret"];
        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrWhiteSpace(webhookSecret) || string.IsNullOrWhiteSpace(signature))
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signature, webhookSecret);
        }
        catch (StripeException)
        {
            return BadRequest();
        }

        if (stripeEvent.Data.Object is not Session session)
            return Ok();

        if (stripeEvent.Type is not "checkout.session.completed" and not "checkout.session.async_payment_succeeded")
            return Ok();
        if (session.PaymentStatus != "paid")
            return Ok();

        try
        {
            revenueBL.RecordPaidStripePurchase(session.Id, session.Metadata, session.AmountTotal,
                session.Currency, session.PaymentStatus);
            return Ok();
        }
        catch (InvalidOperationException)
        {
            return BadRequest();
        }
    }
}
