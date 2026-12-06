using Core.Domain.ValueObjects;
using Microsoft.AspNetCore.RateLimiting;

namespace Adapters.In.WebApi.Mcp;

internal static class HostedMcp
{
    public const string RouteCode = "mcp";
    private const string PolicyName = "mcp-public-demo";
    private const string Endpoint = "/" + RouteCode;

    public static bool Configure(WebApplicationBuilder builder)
    {
        var code = builder.Configuration["Mcp:PublicStatsCode"];
        if (string.IsNullOrWhiteSpace(code))
            return false;

        builder.Services.AddSingleton(new PublicStatsDemo(ShortCode.Create(code).Value));
        builder.Services.AddMcpServer()
            .WithHttpTransport()
            .WithTools<PublicLinkStatsTool>();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(PolicyName, limiter =>
            {
                limiter.PermitLimit = 60;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
        });

        return true;
    }

    public static void Map(WebApplication app)
    {
        // Server-to-server clients may omit Origin. Reject unexpected browser origins.
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments(Endpoint) &&
                context.Request.Headers.TryGetValue("Origin", out var origin) &&
                (origin.Count != 1 || origin[0] != "https://chatgpt.com"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await next();
        });

        app.UseRateLimiter();
        app.MapMcp(Endpoint).RequireRateLimiting(PolicyName);
    }
}

internal sealed record PublicStatsDemo(string Code);
