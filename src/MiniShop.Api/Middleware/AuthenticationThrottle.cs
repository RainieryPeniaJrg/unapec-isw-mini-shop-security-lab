using System.Globalization;
using StackExchange.Redis;

namespace MiniShop.Api.Middleware;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ThrottleAuthenticationAttribute : Attribute;

internal sealed class AuthenticationThrottle(
    RequestDelegate next, IConfiguration config, ILogger<AuthenticationThrottle> logger)
{
    private const int WindowSeconds = 60;
    private readonly int _limit = Math.Clamp(config.GetValue("Authentication:RequestsPerMinute", 30), 1, 300);
    private readonly string _prefix = config["Authentication:RedisPrefix"] ?? "logicstore:auth:";

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<ThrottleAuthenticationAttribute>() is null)
        {
            await next(context);
            return;
        }

        try
        {
            var redis = context.RequestServices.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
            var address = context.Connection.RemoteIpAddress;
            var client = address?.IsIPv4MappedToIPv6 == true ? address.MapToIPv4().ToString() : address?.ToString();
            var count = (long)await redis.ScriptEvaluateAsync("""
                local count = redis.call('INCR', KEYS[1])
                if count == 1 then
                    redis.call('EXPIRE', KEYS[1], ARGV[1])
                end
                return count
                """, [_prefix + (client ?? "local")], [WindowSeconds]);
            if (count > _limit)
            {
                context.Response.Headers.RetryAfter = WindowSeconds.ToString(CultureInfo.InvariantCulture);
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }
        }
        catch (RedisException)
        {
            logger.LogWarning("Distributed authentication rate limiter is unavailable.");
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        await next(context);
    }
}
