using RateLimiter.Api.Core;

namespace RateLimiter.Api.Abstractions;

public interface IRateLimiter
{
    RateLimitResult TryAcquire(string clientKey);
}