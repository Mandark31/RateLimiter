namespace RateLimiter.Api.Security;

public sealed class ApiKeyOptions
{
    public const string SectionName = "ApiKeys";

    // Maps API key -> client ID
    public Dictionary<string, string> Clients { get; init; } = [];
}