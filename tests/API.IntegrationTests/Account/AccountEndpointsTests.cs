using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using API.IntegrationTests.Infrastructure;

namespace API.IntegrationTests.Account;

[Collection(ApiCollection.Name)]
public class AccountEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task GetUserInfo_WhenAnonymous_Returns204()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/account/user-info");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task RegisterThenCookieLogin_ReturnsUserInfoForThatUser()
    {
        // Arrange
        var client = factory.CreateClient(); // handles cookies by default
        var email = $"user-{Guid.NewGuid():N}@test.com";
        const string password = "Pa$$w0rd-Integration1";

        // Act
        var register = await client.PostAsJsonAsync("/api/account/register",
            new { FirstName = "Test", LastName = "User", Email = email, Password = password });
        var login = await client.PostAsJsonAsync("/api/login?useCookies=true",
            new { Email = email, Password = password });
        var userInfo = await client.GetAsync("/api/account/user-info");

        // Assert
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, userInfo.StatusCode);
        using var body = JsonDocument.Parse(await userInfo.Content.ReadAsStringAsync());
        Assert.Equal(email, body.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400ValidationProblem()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/account/register",
            new { FirstName = "Weak", LastName = "Password", Email = "weak@test.com", Password = "123" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task GetOrders_WhenAnonymous_Returns401()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/orders");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
