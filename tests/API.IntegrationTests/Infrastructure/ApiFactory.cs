using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace API.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API (Program.cs) against throwaway SQL Server and Redis containers.
/// Program.cs applies EF migrations and seeds products, delivery methods and the admin user on startup.
/// Requires a running Docker engine.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Same images as docker-compose.yml so tests match local development.
    private readonly MsSqlContainer _sql = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder()
        .WithImage("redis:latest")
        .Build();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_sql.StartAsync(), _redis.StartAsync());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var sqlConnection = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "skinet_integration_tests",
        };

        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", sqlConnection.ConnectionString);
        builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(_sql.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }
}

/// <summary>Shares one <see cref="ApiFactory"/> (and one pair of containers) across all test classes.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
