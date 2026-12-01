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
}
