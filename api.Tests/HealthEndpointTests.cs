using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CarDamageEstimator.Api.Tests;

// Runs the API in memory. The health endpoint doesn't touch the database,
// so this test needs no SQL Server and runs in CI as-is.
public class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory
        .WithWebHostBuilder(b => b.UseSetting("Database:MigrateOnStartup", "false"))
        .CreateClient();

    [Fact]
    public async Task Health_returns_ok_and_healthy_status()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("healthy", body?.Status);
    }

    [Fact]
    public async Task Creating_vehicle_with_missing_make_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/api/vehicles",
            new { year = 2000, make = "", model = "Civic", vin = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private record HealthResponse(string Status, string Environment);
}
