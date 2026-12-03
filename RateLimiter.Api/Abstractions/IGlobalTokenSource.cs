namespace RateLimiter.Api.Abstractions;

public interface IGlobalTokenSource
{
    bool TryTake(out TimeSpan retryAfter);
}