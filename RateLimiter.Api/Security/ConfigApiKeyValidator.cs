using Microsoft.Extensions.Options;
using RateLimiter.Api.Abstractions;

namespace RateLimiter.Api.Security;

public sealed class ConfigApiKeyValidator : IApiKeyValidator
{
    private readonly Dictionary<string, string> _clients;

    public ConfigApiKeyValidator(IOptions<ApiKeyOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Copy once with an ordinal comparer so lookups are case-sensitive and the map can't change at runtime
        _clients = new Dictionary<string, string>(options.Value.Clients, StringComparer.Ordinal);
    }

    public bool TryGetClientId(string apiKey, out string clientId)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            clientId = string.Empty;
            return false;
        }

        return _clients.TryGetValue(apiKey, out clientId!);
    }
}