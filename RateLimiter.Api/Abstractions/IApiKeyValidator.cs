namespace RateLimiter.Api.Abstractions;

public interface IApiKeyValidator
{
    bool TryGetClientId(string apiKey, out string clientId);
}