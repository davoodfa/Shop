using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Shop.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "IntegrationTestDb_" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("UseInMemoryDatabase", "true");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _dbName);
        builder.UseSetting("JwtSettings:SecretKey", "ProductionSecureKeyECommerceSingleStoreMinimum32Characters!");
        builder.UseSetting("Store:Currency", "USD");
        builder.UseEnvironment("Development");
    }
}
