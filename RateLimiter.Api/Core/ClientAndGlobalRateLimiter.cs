using System.Collections.Concurrent;
using RateLimiter.Api.Abstractions;

namespace RateLimiter.Api.Core;

public sealed class ClientAndGlobalRateLimiter : IRateLimiter
{
    private readonly ConcurrentDictionary<string, TokenBucket> _buckets = new();
    private readonly TokenBucketOptions _clientOptions;
    private readonly IGlobalTokenSource _globalSource;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _idleThreshold;
    private readonly int _sweepIntervalCalls;

    private int _callCounter;
    private int _isSweeping;

    public int ActiveClientCount => _buckets.Count;

    public ClientAndGlobalRateLimiter(
        TokenBucketOptions clientOptions,
        IGlobalTokenSource globalSource,
        TimeProvider timeProvider,
        TimeSpan? idleThreshold =  null,
        int sweepIntervalCalls = 1000)
    {
        ArgumentNullException.ThrowIfNull(clientOptions);
        ArgumentNullException.ThrowIfNull(globalSource);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (sweepIntervalCalls <= 0) 
            throw new ArgumentOutOfRangeException(nameof(sweepIntervalCalls), "Sweep interval must be positive");
        
        TimeSpan effectiveIdleThreshold = idleThreshold ?? clientOptions.TimeToFull;

        if (effectiveIdleThreshold < clientOptions.TimeToFull)
        {
            throw new ArgumentException(
                    $"Idle threshold ({effectiveIdleThreshold}) cannot be less than bucket time-to-full ({clientOptions.TimeToFull}).",
                    nameof(idleThreshold));
        }

        _clientOptions = clientOptions;
        _globalSource = globalSource;
        _timeProvider = timeProvider;
        _idleThreshold = effectiveIdleThreshold;
        _sweepIntervalCalls = sweepIntervalCalls;
    }

    public RateLimitResult TryAcquire(string clientKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientKey);

        MaybeTriggerInlineSweep();

        TokenBucket clientBucket = _buckets.GetOrAdd(clientKey,
            static (_, state) => new TokenBucket(state.options, state.timeProvider),
            (options: _clientOptions, timeProvider: _timeProvider));
        
        if (!clientBucket.TryConsume(out TimeSpan clientRetryAfter))
        {
            return RateLimitResult.Rejected(clientRetryAfter, RejectReason.ClientLimit);
        }

        if (!_globalSource.TryTake(out TimeSpan globalRetryAfter))
        {
            clientBucket.Refund();
            return RateLimitResult.Rejected(globalRetryAfter, RejectReason.GlobalLimit);
        }
        return RateLimitResult.Success();
    }

    private void MaybeTriggerInlineSweep()
    {
        int count = Interlocked.Increment(ref _callCounter);

        if (count < _sweepIntervalCalls)
        {
            return;
        }

        if (Interlocked.CompareExchange(ref _isSweeping, 1, 0) != 0)
        {
            return;
        }
        try
        {
            Interlocked.Exchange(ref _callCounter, 0);
            SweepIdleBuckets();

        }
        finally
        {
            Volatile.Write(ref _isSweeping, 0);
        }
    }

    private void SweepIdleBuckets()
    {
        long now = _timeProvider.GetTimestamp();

        foreach(KeyValuePair<string, TokenBucket> entry in _buckets)
        {
            if(entry.Value.IsIdle(now, _idleThreshold))
            {
                _buckets.TryRemove(entry.Key, out _);
            }
        }
    }
}