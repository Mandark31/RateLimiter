using RateLimiter.Api.Abstractions;
using RateLimiter.Api.Core;

namespace RateLimiter.Api.Middleware;

public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimiter _rateLimiter;

    public RateLimitingMiddleware(RequestDelegate next, IRateLimiter rateLimiter)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(rateLimiter);

        _next = next;
        _rateLimiter = rateLimiter;
    }
    
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string clientKey = _ResolveClientKey(context);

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

    private static string _ResolveClientKey(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Api-Key", out var apiKey) && !string.IsNullOrWhiteSpace(apiKey))
        {
            return apiKey.ToString();
        }

        // Shared anonymous bucket prevents spoofed/missing headers from causing unbounded dictionary growth
        return context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
    }
}