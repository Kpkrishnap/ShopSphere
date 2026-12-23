using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ShopSphere.IntegrationTests.Endpoints;

public class ShopSphereWebFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=(localdb)\\MSSQLLocalDB;Database=ShopSphereTestDb;Trusted_Connection=True;TrustServerCertificate=True");
        builder.UseSetting("Database:AutoMigrateOnStartup", "false");
        builder.UseSetting("Hangfire:Enabled", "false");
        builder.UseSetting("Redis:Enabled", "false");
        builder.UseSetting("Jwt:Issuer", "ShopSphere");
        builder.UseSetting("Jwt:Audience", "ShopSphereClient");
        builder.UseSetting("Jwt:SecretKey", "IntegrationTestOnlySecretKey_Minimum32Chars!");
    }
}

public class ApiSmokeIntegrationTests(ShopSphereWebFactory factory) : IClassFixture<ShopSphereWebFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task HealthLive_ShouldReturnOk()
    {
        var response = await _client.GetAsync("/health/live");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SystemStatus_ShouldReturnOkWithApiEnvelope()
    {
        var response = await _client.GetAsync("/api/v1/system/status");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("ShopSphere API");
    }

    [Fact]
    public async Task ProtectedEndpoints_ShouldReturnUnauthorizedWithoutToken()
    {
        var cartResponse = await _client.GetAsync("/api/v1/cart");
        cartResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var adminResponse = await _client.GetAsync("/api/v1/admin/dashboard");
        adminResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
