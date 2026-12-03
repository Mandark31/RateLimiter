namespace RateLimiter.Api.Core;

public sealed class TokenBucketOptions
{
    public double RefillPerSecond { get; }
    public double Capacity { get; }
    public TimeSpan TimeToFull => TimeSpan.FromSeconds(Capacity / RefillPerSecond); // Time required for an empty bucket to completely refill

    public TokenBucketOptions(double refillPerSecond, double capacity)
    {
        if (refillPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(refillPerSecond), "Refill rate must be positive.");
        }
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }
        RefillPerSecond = refillPerSecond;
        Capacity = capacity;
    }

    // Sustained 100 req/min (~1.67/s) with burst capacity of 10
    public static readonly TokenBucketOptions DefaultClient = new (
        refillPerSecond: 100.0 / 60.0,
        capacity: 10.0);

    // Safety net above 5K peak RPS to protect downstream dependencies
    public static readonly TokenBucketOptions DefaultGlobal = new (
        refillPerSecond: 8000.0,
        capacity: 8000.0);
}