using System.Net;
using System.Net.Http.Json;
using API.IntegrationTests.Infrastructure;
using Core.Entities;

namespace API.IntegrationTests.Cart;

[Collection(ApiCollection.Name)]
public class CartEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task UpdateCartThenGet_ReturnsCartStoredInRedis()
    {
        // Arrange
        var client = factory.CreateClient();
        var cartId = $"cart-{Guid.NewGuid():N}";
        var cart = new ShoppingCart
        {
            Id = cartId,
            Items =
            [
                new CartItem
                {
                    ProductId = 1,
                    ProductName = "Test boots",
                    Price = 10m,
                    Quantity = 2,
                    PictureUrl = "/images/products/boot-ang1.png",
                    Brand = "Angular",
                    Type = "Boots",
                },
            ],
        };

        // Act
        var update = await client.PostAsJsonAsync("/api/cart", cart);
        var stored = await client.GetFromJsonAsync<ShoppingCart>($"/api/cart?id={cartId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.NotNull(stored);
        var item = Assert.Single(stored.Items);
        Assert.Equal(2, item.Quantity);
    }

    [Fact]
    public async Task GetCart_WithUnknownId_ReturnsEmptyCart()
    {
        // Arrange
        var client = factory.CreateClient();
        var cartId = $"missing-{Guid.NewGuid():N}";

        // Act
        var cart = await client.GetFromJsonAsync<ShoppingCart>($"/api/cart?id={cartId}");

        // Assert
        Assert.NotNull(cart);
        Assert.Equal(cartId, cart.Id);
        Assert.Empty(cart.Items);
    }
}
