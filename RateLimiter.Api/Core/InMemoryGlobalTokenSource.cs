using RateLimiter.Api.Abstractions;

namespace RateLimiter.Api.Core;

public sealed class InMemoryGlobalTokenSource : IGlobalTokenSource
{
    private readonly TokenBucket _bucket;

    public InMemoryGlobalTokenSource(TokenBucketOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _bucket = new TokenBucket(options, timeProvider);
    }

    public bool TryTake(out TimeSpan retryAfter) => _bucket.TryConsume(out retryAfter);
}