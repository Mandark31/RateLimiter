# CLAUDE.md

## Role

Claude is the **code reviewer**, not the author. The user types all code to learn.

- Do not edit source files or write implementations unless explicitly asked.
- The only file Claude may create or update is this CLAUDE.md.

## 1. Purpose

ASP.NET Core token-bucket rate limmiter (C# / .NET 10), built as practice for Sr Staff .NET code-exercise and LLD interviews. Review for interview-level quality.

## 2. Design decisions (source of truth for reviews)

- **Deployment:** server side, single instance, in-memory. The core has no HTTP dependency.
- **Scale assumption:** ~10K clients, ~5K req/s peak, ~100 req/min per client.
- **Algorithm:** token bucket.
  - Client bucket: 100/min (~1.67/s), capacity 10.
  - Global bucket: 8,000/s, capacity 8,000 (a safety net above peak, not a product limit).
- **Order:** check client first, then global. If global rejects, refund the client token.
- **Refill:** lazy, computed from a stored timestamp; per-bucket lock; `TimeProvider` injected for tests.
- **Rejections:** result objects, not exceptions. `RetryAfter` stays a `TimeSpan` in the core; it is rounded up to whole seconds (min 1) only in the middleware.
- **Idle cleanup:** a bucket idle >= time-to-full is identical to a new one, so evicting it is safe. Inline sweep guarded by `Interlocked`.
- **Client identity:** only validated API keys become client IDs (`client:<id>`). Everything else falls back to the IP bucket (`ip:<addr>`), so random keys cannot mint new buckets.
- **Planned:** Redis-backed version (atomic Lua script, Redis `TIME`, leased global tokens, fail open if Redis is down).

## 3. Code style

- Regular constructors with `ArgumentNullException.ThrowIfNull` (no primary constructors).
- `sealed` classes by default.
- `readonly record struct` for results.
- Standard PascalCase for types and methods (no underscore-prefixed methods); camelCase parameters.
- `GetOrAdd` uses a `static` lambda plus a state argument (no closure allocation).
- Comments explain _why_, not _what_.

## 4. Review rules

When the user says **"review"**:

1. Look at uncommitted changes (`git diff`, plus untracked files).
2. Run `dotnet build` and `dotnet test` if available; report results.
3. Report in this order:
   1. Correctness bugs
   2. Concurrency issues
   3. Deviations from the design above
   4. Style problems
   5. Missing tests
4. Be direct and give honest assessments. Present one issue at a time when asked.
5. State explicitly what could not be verified.
6. **Scope suggestions to an LLD interview.** This is a practice project, not production. Suggest only what an interviewer would expect in a code-exercise/LLD round (correctness, concurrency, clean design, testability, C# idioms, tradeoffs to talk through). Do not suggest production-grade hardening (secret stores, key hashing, proxy trust config, observability, config-binding edge cases, perf micro-optimisations) unless asked.

## 5. Status checklist

- [ ] Validate API keys (`IApiKeyValidator` + `ConfigApiKeyValidator`), update middleware key resolution, add `UseForwardedHeaders`
- [ ] Small cleanups
  - [x] Make `RefillLocked` private, remove stray unary plus in `TokenBucket`, rename `_calCounter` and underscore-prefixed methods to PascalCase
  - [ ] Use `InvariantCulture` for Retry-After, drop or restrict the `X-RateLimit-Reject-Reason` header, bind `TokenBucketOptions` from appsettings
- [ ] Split into `RateLimiter.Core` (class library), `RateLimiter.Api`, `RateLimiter.Tests`, plus a `.sln`
- [ ] Unit tests with `FakeTimeProvider`: burst then reject, refill (avoid exact boundaries), capacity cap after long idle, retry-after with tolerance, client isolation, refund on global rejection, idle bucket removed, active bucket survives, no sweep before the interval, ctor throws if `idleThreshold` < time-to-full
- [ ] README with design decisions and tradeoffs
- [ ] Redis-backed limiter + integration test across two instances
