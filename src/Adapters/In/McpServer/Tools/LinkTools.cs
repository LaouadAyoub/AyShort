using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace AyShort.McpServer.Tools;

[McpServerToolType]
public sealed class LinkTools
{
    [McpServerTool(Name = "create_short_link", ReadOnly = false, Destructive = false,
        Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [Description("Creates and saves a new AyShort link for a destination URL. Returns its code and short URL.")]
    public static Task<CreatedShortLink> CreateShortLink(
        [Description("The absolute HTTP or HTTPS destination URL.")] string url,
        AyShortApiClient api,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var destination)
            || destination.Scheme is not ("http" or "https"))
        {
            throw new McpException("Enter an absolute HTTP or HTTPS URL.");
        }

        return api.CreateShortLinkAsync(url, cancellationToken);
    }

    [McpServerTool(Name = "get_link_stats", ReadOnly = true, Destructive = false,
        Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Looks up saved statistics for an AyShort code without opening the link. Clicks counts recorded accesses, including repeat and automated requests.")]
    public static Task<LinkStatistics> GetLinkStats(
        [Description("The AyShort short code, such as abc123. Enter the code rather than the full URL.")] string code,
        AyShortApiClient api,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new McpException("An AyShort short code is required.");

        // Keep the code in one path segment. The API validates the short-code format.
        if (code is "." or "..")
            throw new McpException("Enter an AyShort short code.");

        return api.GetLinkStatsAsync(code, cancellationToken);
    }
}
