using API.Extensions;
using API.SignalR;
using Core.Entities;
using Core.Entities.OrderAggregate;
using Core.Interfaces;
using Core.Specifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Stripe;

namespace API.Controllers;

public class PaymentsController(IPaymentService paymentService,
                               IUnitOfWork unit, ILogger<PaymentsController> logger,
                               IConfiguration config,
                               IHubContext<SignalR.NotificationHub> hubContext) : BaseApiController
{
    private readonly string _whSecret = config["StripeSettings:WhSecret"]!;

    [Authorize]
    [HttpPost("{cartId}")]
    public async Task<ActionResult<ShoppingCart>> CreateOrUpdateIntent(string cartId)
    {
        var cart = await paymentService.CreateOrUpdatePaymentIntent(cartId);

        if (cart == null)
        {
            logger.LogWarning("CreateOrUpdateIntent: problem with cart {CartId}", cartId);
            return BadRequest("Problem with your cart");
        }

        return Ok(cart);
    }

    [HttpGet("delivery-methods")]
    public async Task<ActionResult<IReadOnlyList<DeliveryMethod>>> GetDeliveryMethods()
    {
        return Ok(await unit.Repository<DeliveryMethod>().ListAllAsync());
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> StripeWebhook()
    {
        var json = await new StreamReader(Request.Body).ReadToEndAsync();

        try
        {
            var stripeEvent = ConstructStripeEvent(json);

            logger.LogInformation("StripeWebhook received event {EventType} ({EventId})",
                stripeEvent.Type, stripeEvent.Id);

            if (stripeEvent.Data.Object is not PaymentIntent intent)
            {
                return BadRequest("Invalid event data.");
            }

            await HandlePaymentIntentSucceeded(intent);

            return Ok();
        }
        catch (StripeException ex)
        {
            logger.LogError(ex, "Stripe webhook error");
            return StatusCode(StatusCodes.Status500InternalServerError, "Webhook error");
        }
        catch (System.Exception ex)
        {
            logger.LogError(ex, "An unexpected error occured");
            return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected error occured");
        }
    }

    private async Task HandlePaymentIntentSucceeded(PaymentIntent intent)
    {
        if (intent.Status == "succeeded")
        {
            var spec = new OrderSpecification(intent.Id, true);

            var order = await unit.Repository<Order>().GetEntityWithSpec(spec);

            // The Order is created before confirming payment with Stripe (see checkout.component.ts),
            // so it should already exist by the time this webhook fires. If it's still missing, we log
            // and return Ok() rather than throw, which tells Stripe delivery succeeded and stops retries.
            //
            // The instructor's version (skinet-2024) throws here instead:
            //   var order = await unit.Repository<Order>().GetEntityWithSpec(spec)
            //       ?? throw new Exception("Order not found");
            // That 500s back to Stripe, which relies on Stripe's own webhook retry (with backoff) to
            // find the order on a later attempt - a safety net this version doesn't have.
            if (order == null)
            {
                logger.LogWarning("Order not found for payment intent {PaymentIntentId}", intent.Id);
                return;
            }

            var orderTotalInCents = (long)Math.Round(order.GetTotal() * 100,
                MidpointRounding.AwayFromZero);

            if (orderTotalInCents != intent.Amount)
            {
                logger.LogWarning(
                    "Order {OrderId} total mismatch: order total {OrderTotal} cents vs intent amount {IntentAmount} cents",
                    order.Id, orderTotalInCents, intent.Amount);
                order.Status = OrderStatus.PaymentMismatch;
            }
            else
            {
                order.Status = OrderStatus.PaymentReceived;
            }

            await unit.Complete();

            logger.LogInformation("Order {OrderId} status updated to {Status}", order.Id, order.Status);

            var connectionId = NotificationHub.GetConnectionIdByEmail(order.BuyerEmail);

            if (!string.IsNullOrEmpty(connectionId))
            {
                await hubContext.Clients.Client(connectionId)
                    .SendAsync("OrderCompleteNotification", order.ToDto());
            }
            else
            {
                logger.LogWarning("No active SignalR connection found for {BuyerEmail}, notification not sent",
                    order.BuyerEmail);
            }
        }
    }

    private Event ConstructStripeEvent(string json)
    {
        try
        {
            return EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"],
                _whSecret, throwOnApiVersionMismatch: false);
        }
        catch (System.Exception ex)
        {
            logger.LogError(ex, "Failed to construct stripe event");
            throw new StripeException("Invalid signature");
        }
    }
}