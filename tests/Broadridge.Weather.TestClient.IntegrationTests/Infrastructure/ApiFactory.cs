using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Broadridge.Weather.TestClient.IntegrationTests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ApiKey = "a-key-for-integration-tests";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ApiKey", ApiKey);
}
