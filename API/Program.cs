using API.Middleware;
using API.RequestHelpers;
using API.SignalR;
using Core.Entities;
using Core.Interfaces;
using Infrastructure.Data;
using Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddDbContext<StoreContext>(opt =>
{
    // Retry transient SQL errors, such as 40613 while the Azure SQL serverless database resumes from
    // auto-pause. Without it, startup migrations fail after a deploy and the app stays down (500.30).
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 10,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null));
});
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddCors();
builder.Services.AddSingleton<IConnectionMultiplexer>(config =>
{
    var connString = builder.Configuration.GetConnectionString("Redis")
        ?? throw new Exception("Cannot get redis connection string");
    var configuration = ConfigurationOptions.Parse(connString, true);
    // Keep retrying in the background instead of throwing when Redis is briefly unreachable.
    configuration.AbortOnConnectFail = false;
    return ConnectionMultiplexer.Connect(configuration);
});
builder.Services.AddSingleton<ICartService, CartService>();
builder.Services.AddSingleton<IResponseCacheService, ResponseCacheService>();

builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<AppUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<StoreContext>();

builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddSignalR();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Show defaults such as PageIndex = 1 and PageSize = 6 in the parameter fields.
    options.ParameterFilter<SwaggerQueryDefaultsFilter>();

    // "Authorize" button: paste the accessToken from POST /api/login (without ?useCookies=true).
    // AddIdentityApiEndpoints accepts both bearer tokens and the cookie the Angular client uses.
    var bearerScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Call POST /api/login, then paste the accessToken here (no 'Bearer ' prefix).",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", bearerScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [bearerScheme] = [] });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Swagger UI at /swagger (Development only; launchSettings.json opens it on start).
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        // Show the parameter text boxes and Execute button without clicking "Try it out" first.
        options.EnableTryItOutByDefault();

        // Login panel above the endpoint list: shows the token with a Copy button and authorizes Swagger.
        var loginPanel = Path.Combine(app.Environment.ContentRootPath, "Swagger", "swagger-login-panel.js");
        if (File.Exists(loginPanel))
        {
            options.HeadContent = $"<script>{File.ReadAllText(loginPanel)}</script>";
        }
    });

    // `dotnet run` ignores launchSettings.json "launchBrowser", so open Swagger ourselves.
    // Only when the launch profile sets OPEN_SWAGGER=true (not in tests, CI or Azure).
    if (app.Configuration.GetValue<bool>("OPEN_SWAGGER"))
    {
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            var baseUrl = app.Urls.FirstOrDefault(u => u.StartsWith("https")) ?? app.Urls.FirstOrDefault();
            if (baseUrl is null) return;
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo($"{baseUrl}/swagger") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not open the browser for Swagger: {ex.Message}");
            }
        });
    }
}

app.UseCors(x => x.AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials()
                  .WithOrigins("http://localhost:4200", "https://localhost:4200")
);

app.UseAuthentication();
app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
// app.MapIdentityApi<AppUser>(); --> Default Identity Controller
app.MapGroup("api").MapIdentityApi<AppUser>(); // api/login
app.MapHub<NotificationHub>("/hub/notifications");
app.MapFallbackToController("Index", "Fallback");

try
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<StoreContext>();
    var userManager = services.GetRequiredService<UserManager<AppUser>>();
    await context.Database.MigrateAsync();
    await StoreContextSeed.SeedAsync(context, userManager);
}
catch (System.Exception ex)
{
    Console.WriteLine(ex);
    throw;
}

app.Run();

// Exposes the implicit Program class to tests/API.IntegrationTests (WebApplicationFactory<Program>).
public partial class Program { }