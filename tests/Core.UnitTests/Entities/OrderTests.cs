using Core.Entities;
using Core.Entities.OrderAggregate;

namespace Core.UnitTests.Entities;

public class OrderTests
{
    [Fact]
    public void GetTotal_SubtractsDiscountAndAddsDeliveryPrice()
    {
        // Arrange
        var order = new Order
        {
            BuyerEmail = "buyer@test.com",
            PaymentIntentId = "pi_test",
            Subtotal = 100m,
            Discount = 15m,
            DeliveryMethod = new DeliveryMethod
            {
                ShortName = "UPS1",
                DeliveryTime = "1-2 Days",
                Description = "Fastest delivery time",
                Price = 10m,
            },
        };

        // Act
        var total = order.GetTotal();

        // Assert
        Assert.Equal(95m, total);
    }
}
