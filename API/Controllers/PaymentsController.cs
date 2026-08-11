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

        if (cart == null) return BadRequest("Problem with your cart");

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

            Order? order = null;
            // Retry up to 5 times with 2-second intervals (10s total)
            for (int i = 0; i < 5; i++)
            {
                order = await unit.Repository<Order>().GetEntityWithSpec(spec);

                if (order != null) break;

                logger.LogInformation(
                    "Order not found for payment intent {PaymentIntentId}, attempt {Attempt}",
                    intent.Id, i + 1);

                await Task.Delay(2000);
            }

            if (order == null)
            {
                logger.LogWarning(
                    "Order not found for payment intent {PaymentIntentId} after retries",
                    intent.Id);
                return;
            }

            logger.LogInformation(
                "Order {OrderId} found for payment intent {PaymentIntentId}",
                order.Id, intent.Id);

            if ((long)order.GetTotal() * 100 != intent.Amount)
            {
                order.Status = OrderStatus.PaymentMismatch;
            }
            else
            {
                order.Status = OrderStatus.PaymentReceived;
            }

            await unit.Complete();

            var connectionId = NotificationHub.GetConnectionIdByEmail(order.BuyerEmail);

            if (!string.IsNullOrEmpty(connectionId))
            {
                await hubContext.Clients.Client(connectionId)
                    .SendAsync("OrderCompleteNotification", order.ToDto());
            }
        }
    }

    /*
        private async Task HandlePaymentIntentSucceeded(PaymentIntent intent)
        {

            if (intent.Status == "succeeded")
            {
                var spec = new OrderSpecification(intent.Id, true);

                // var order = await unit.Repository<Order>().GetEntityWithSpec(spec)
                //     ?? throw new Exception("Order not found");

                var order = await unit.Repository<Order>().GetEntityWithSpec(spec);

                // Webhook can arrive before order creation; don't fail Stripe delivery.
                // This is a little derailed from the course material but it was the only way that the webhook would work
                if (order == null)
                {
                    logger.LogWarning("Order not found for payment intent {PaymentIntentId}", intent.Id);
                    return;
                }
                else
                {
                    logger.LogInformation("Order {OrderId} found for payment intent {PaymentIntentId}", order.Id, intent.Id);
                }

                if ((long)order.GetTotal() * 100 != intent.Amount)
                {
                    order.Status = OrderStatus.PaymentMismatch;
                }
                else
                {
                    order.Status = OrderStatus.PaymentReceived;
                }

                await unit.Complete();

                // TODO: SignalR

            }
        }

    */
    private Event ConstructStripeEvent(string json)
    {
        try
        {
            return EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"],
                _whSecret);
        }
        catch (System.Exception ex)
        {
            logger.LogError(ex, "Failed to construct stripe event");
            throw new StripeException("Invalid signature");
        }
    }
}