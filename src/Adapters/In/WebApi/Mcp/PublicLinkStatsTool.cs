using System.ComponentModel;
using System.Text.Json.Serialization;
using Core.Application.DTOs;
using Core.Application.Ports.In;
using Core.Domain.Exceptions;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Adapters.In.WebApi.Mcp;

[McpServerToolType]
internal sealed class PublicLinkStatsTool
{
    [McpServerTool(Name = "get_link_stats", ReadOnly = true, Destructive = false,
        Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Reads recorded accesses and dates for the configured public AyShort demo link without opening it.")]
    public static async Task<PublicLinkStatistics> GetLinkStats(
        [Description("The public AyShort demo code. On ayshort.cc, use ayshort-demo.")] string code,
        PublicStatsDemo demo,
        IGetStats getStats,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(code, demo.Code, StringComparison.Ordinal))
            throw new McpException("This endpoint can only look up the configured public demo link.");

        try
        {
            var stats = await getStats.ExecuteAsync(new GetStatsRequest(demo.Code), cancellationToken);
            return new PublicLinkStatistics(demo.Code, stats.CreatedAt, stats.Clicks, stats.LastAccess, stats.Expiration);
        }
        catch (NotFoundException)
        {
            throw new McpException("The AyShort demo link was not found.");
        }
        catch (InfrastructureException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new McpException("AyShort could not load demo statistics. Try again later.");
        }
    }
}

internal sealed record PublicLinkStatistics(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("clicks")] int Clicks,
    [property: JsonPropertyName("lastAccess"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] DateTimeOffset? LastAccess,
    [property: JsonPropertyName("expiration"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] DateTimeOffset? Expiration);
