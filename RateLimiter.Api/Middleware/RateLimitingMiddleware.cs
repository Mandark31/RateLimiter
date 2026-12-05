using RateLimiter.Api.Abstractions;
using RateLimiter.Api.Core;

namespace RateLimiter.Api.Middleware;

public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimiter _rateLimiter;
    private readonly IApiKeyValidator _apiKeyValidator;

    public RateLimitingMiddleware(RequestDelegate next, IRateLimiter rateLimiter, IApiKeyValidator apiKeyValidator)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(rateLimiter);
        ArgumentNullException.ThrowIfNull(apiKeyValidator);

        _next = next;
        _rateLimiter = rateLimiter;
        _apiKeyValidator = apiKeyValidator;
    }
    
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string clientKey = ResolveClientKey(context);

        RateLimitResult result  = _rateLimiter.TryAcquire(clientKey);

        if(!result.Allowed)
        {
            // Round up to whole seconds (minimum 1s) per RFC 7231 Retry-After specification            
            int retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(result.RetryAfter.TotalSeconds));

            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
            context.Response.Headers["X-RateLimit-Reject-Reason"] = result.Reason.ToString();

            await context.Response.WriteAsync("Too Many Requests", context.RequestAborted);
            return;
        }

        await _next(context);
    }

    private string ResolveClientKey(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Api-Key", out var header) 
            && !string.IsNullOrWhiteSpace(header)
            && _apiKeyValidator.TryGetClientId(header.ToString(), out string clientId))
        {
            return $"client:{clientId}";
        }

        // Unknown or missing keys share their IP's bucket, so random keys can't mint new buckets
        return $"ip:{context.Connection.RemoteIpAddress}";
    }
}