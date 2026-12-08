using System.Security.Claims;
using System.Threading.RateLimiting;

namespace UrlShortener.Api.Installers
{
    public static class RateLimitInstaller
    {
        public static WebApplicationBuilder InstallRateLimiting(this WebApplicationBuilder builder)
        {
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy("authRateLimit", httpContext =>
                    RateLimitPartition.GetTokenBucketLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new TokenBucketRateLimiterOptions
                        {
                            TokenLimit = 5,
                            TokensPerPeriod = 1,
                            ReplenishmentPeriod = TimeSpan.FromSeconds(12),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("createUrl", httpContext =>
                {
                    string ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    string? userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

                    return RateLimitPartition.GetTokenBucketLimiter(
                        partitionKey: userId is null ? $"ip:{ip}" : $"user:{userId}",
                        factory: _ => new TokenBucketRateLimiterOptions
                        {
                            TokenLimit = 5,
                            TokensPerPeriod = 1,
                            ReplenishmentPeriod = TimeSpan.FromSeconds(60),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
                    

                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new
                        {
                            detail = "Too many attempts. Please try again later."
                        },
                        cancellationToken);
                };
            });

            return builder;
        }
    }
}