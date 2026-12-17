using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;
using Shop.Api.HealthChecks;
using Shop.Api.Middlewares;
using Shop.Application;
using Shop.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// 1. Configure Serilog Structured Logging
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// 2. Add Application & Infrastructure Services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// 3. Add Controllers & API features
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

// 4. Configure CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(_ => true)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

// Validate Production Security
if (app.Environment.IsProduction())
{
    var secretKey = builder.Configuration["JwtSettings:SecretKey"];
    if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Contains("TemporarySuperSecretKey") || secretKey.Length < 32)
    {
        throw new InvalidOperationException("Production configuration error: 'JwtSettings:SecretKey' must be securely configured via environment variables and must be at least 32 characters long.");
    }
}

// 5. Configure Middleware Pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSerilogRequestLogging();

// CORS MUST BE PLACED BEFORE HTTPS REDIRECTION AND AUTHENTICATION
app.UseCors("DefaultCorsPolicy");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Single-Store E-Commerce API")
               .WithTheme(ScalarTheme.Moon)
               .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

// 6. Migrate Database & Seed initial identity roles, default administrator, CMS and SEO data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<Shop.Infrastructure.Persistence.ShopDbContext>();
    if (context.Database.IsRelational())
    {
        await context.Database.MigrateAsync();
    }
}

await Shop.Infrastructure.Persistence.IdentityDataSeeder.SeedAsync(app.Services);
await Shop.Infrastructure.Persistence.CmsAndSeoDataSeeder.SeedAsync(app.Services);
await Shop.Infrastructure.Persistence.PaymentGatewaySeeder.SeedAsync(app.Services);
await Shop.Infrastructure.Persistence.NotificationSeeder.SeedAsync(app.Services);

// Demo data seeding is restricted to development environment and governed by bootstrap state
if (!app.Environment.IsProduction())
{
    await Shop.Infrastructure.Persistence.GroceryDemoDataSeeder.SeedAsync(app.Services);
}

app.Run();

// Required for WebApplicationFactory in Integration Tests
public partial class Program { }
