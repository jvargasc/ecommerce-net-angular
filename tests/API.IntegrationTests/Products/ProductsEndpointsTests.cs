using System.Net;
using System.Net.Http.Json;
using API.IntegrationTests.Infrastructure;
using Core.Entities;

namespace API.IntegrationTests.Products;

[Collection(ApiCollection.Name)]
public class ProductsEndpointsTests(ApiFactory factory)
{
    private record PagedResponse<T>(int Count, List<T> Data);

    [Fact]
    public async Task GetProducts_ReturnsSeededProductsInPages()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/products?pageSize=5");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponse<Product>>();
        Assert.NotNull(page);
        Assert.True(page.Count >= 18, $"Expected the 18 seeded products, got {page.Count}");
        Assert.Equal(5, page.Data.Count);
    }

    [Fact]
    public async Task GetProduct_WithUnknownId_Returns404()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/products/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetBrands_ReturnsDistinctBrands()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var brands = await client.GetFromJsonAsync<List<string>>("/api/products/brands");

        // Assert
        Assert.NotNull(brands);
        Assert.NotEmpty(brands);
        Assert.Equal(brands.Count, brands.Distinct().Count());
    }

    [Fact]
    public async Task CreateProduct_WhenAnonymous_Returns401()
    {
        // Arrange
        var client = factory.CreateClient();
        var product = new
        {
            Name = "Test product",
            Description = "Created by an integration test",
            Price = 10m,
            PictureUrl = "/images/products/placeholder.png",
            Type = "Boots",
            Brand = "Angular",
            QuantityInStock = 1,
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/products", product);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
