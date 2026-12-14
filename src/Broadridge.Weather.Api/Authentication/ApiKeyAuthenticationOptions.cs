using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;

namespace Broadridge.Weather.Api.Authentication;

public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    [Required(ErrorMessage = "The ApiKey setting is not configured.")]
    public string ApiKey { get; set; } = "";
}
