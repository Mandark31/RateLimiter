namespace RateLimiter.Api.Core;

public sealed class TokenBucket
{
    private readonly double _refillPerSecond;
    private readonly double _capacity;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _lock = new();
    private double _tokens;
    private long _lastActivityTimestamp;

    public TokenBucket(TokenBucketOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        
        _refillPerSecond = options.RefillPerSecond;
        _capacity = options.Capacity;
        _timeProvider = timeProvider;

        // Start full so initial bursts are permitted
        _tokens = _capacity;
        _lastActivityTimestamp = _timeProvider.GetTimestamp();
    }

    public bool TryConsume(out TimeSpan retryAfter)
    {
        lock (_lock)
        {
            long now = _timeProvider.GetTimestamp();
            RefillLocked(now);

            if(_tokens >= 1.0)
            {
                _tokens -= 1.0;
                _lastActivityTimestamp = now;
                retryAfter = TimeSpan.Zero;
                return true;
            }

            double deficit = 1.0 - _tokens;
            retryAfter = TimeSpan.FromSeconds(deficit / +_refillPerSecond);
            return false;
        }
    }

    public void Refund()
    {
        lock(_lock)
        {
            // Cap at capacity so refunds never inflate burst allowance beyond configured ceiling            
            _tokens = Math.Min(_capacity, _tokens + 1.0);
        }
    }

    public bool IsIdle(long nowTimestamp, TimeSpan threshold)
    {
        lock(_lock)
        {
            TimeSpan idleDuration = _timeProvider.GetElapsedTime(_lastActivityTimestamp, nowTimestamp);
            return idleDuration >= threshold;
        }
    }

    public void RefillLocked(long nowTimestamp)
    {
        TimeSpan elapsed = _timeProvider.GetElapsedTime(_lastActivityTimestamp, nowTimestamp);

        if(elapsed <= TimeSpan.Zero)
        {
            return;
        }

        double tokensToAdd = elapsed.TotalSeconds * _refillPerSecond;
        if(tokensToAdd > 0)
        {
            _tokens = Math.Min(_capacity, _tokens + tokensToAdd);
            _lastActivityTimestamp = nowTimestamp;
        }
    }

}