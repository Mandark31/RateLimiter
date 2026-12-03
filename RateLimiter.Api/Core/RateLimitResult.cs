namespace RateLimiter.Api.Core;

public readonly record struct RateLimitResult(
    bool Allowed,
    TimeSpan RetryAfter,
    RejectReason Reason)
{
    public static RateLimitResult Success() => new (
        Allowed: true,
        RetryAfter: TimeSpan.Zero,
        Reason: RejectReason.None);
    
    public static RateLimitResult Rejected(TimeSpan retryAfter, RejectReason reason) => new (
        Allowed: false,
        RetryAfter: retryAfter,
        Reason: reason);
}