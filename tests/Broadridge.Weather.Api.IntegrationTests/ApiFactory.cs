using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Broadridge.Weather.Api.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ApiKey = "a-key-for-integration-tests";

    public ApiFactory()
    {
        // Following redirects reads the whole upload before sending it.
        ClientOptions.AllowAutoRedirect = false;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ApiKey", ApiKey);
}
