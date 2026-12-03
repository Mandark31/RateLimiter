namespace RateLimiter.Api.Core;

public enum RejectReason
{
    None = 0,
    ClientLimit = 1,
    GlobalLimit = 2
}