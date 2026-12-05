using RateLimiter.Api.Abstractions;
using RateLimiter.Api.Core;
using RateLimiter.Api.Middleware;
using RateLimiter.Api.Security;
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IGlobalTokenSource>(sp =>
    new InMemoryGlobalTokenSource(
        TokenBucketOptions.DefaultGlobal,
        sp.GetRequiredService<TimeProvider>()));

builder.Services.AddSingleton<IRateLimiter>(sp =>
    new ClientAndGlobalRateLimiter(
        TokenBucketOptions.DefaultClient,
        sp.GetRequiredService<IGlobalTokenSource>(),
        sp.GetRequiredService<TimeProvider>()));

builder.Services.Configure<ApiKeyOptions>(
    builder.Configuration.GetSection(ApiKeyOptions.SectionName));
builder.Services.AddSingleton<IApiKeyValidator, ConfigApiKeyValidator>();

var app = builder.Build();

app.UseMiddleware<RateLimitingMiddleware>();
app.MapGet("/api/orders", () => Results.Ok(new { Status = "Order accepted" }));

app.Run();
