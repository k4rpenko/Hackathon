using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GateGuide.Assistant;

public static class AssistantRegistration
{
    public const string RatePolicy = "flight-assistant";

    public static IServiceCollection AddFlightAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AssistantOptions>().Bind(configuration.GetSection("FlightAssistant"))
            .Validate(options => GetBaseAddress(options.BaseUrl) is not null,
                "FlightAssistant:BaseUrl must be an absolute HTTPS URL without credentials, a query, or a fragment.")
            .ValidateOnStart();
        services.AddScoped<FlightEvidenceStore>();
        services.AddHttpClient(RatePolicy, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<AssistantOptions>>().Value;
            client.BaseAddress = GetBaseAddress(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(20);
            client.MaxResponseContentBufferSize = 256 * 1024;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped(sp => new FlightAssistant(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(RatePolicy),
            sp.GetRequiredService<FlightEvidenceStore>(),
            sp.GetRequiredService<IOptions<AssistantOptions>>(),
            sp.GetRequiredService<ILogger<FlightAssistant>>()));
        services.AddRateLimiter(options => options.AddPolicy(RatePolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 8,
                    Window = TimeSpan.FromMinutes(1)
                })));
        return services;
    }

    private static Uri? GetBaseAddress(string baseUrl) =>
        Uri.TryCreate(baseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0 &&
        uri.Query.Length == 0 && uri.Fragment.Length == 0
            ? uri
            : null;
}
