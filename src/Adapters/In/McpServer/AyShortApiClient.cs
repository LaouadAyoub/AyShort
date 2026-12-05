using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol;

namespace AyShort.McpServer;

public sealed class AyShortApiClient(HttpClient client)
{
    public async Task<CreatedShortLink> CreateShortLinkAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.PostAsJsonAsync("/links", new { url }, cancellationToken);

            if (response.StatusCode != HttpStatusCode.Created)
            {
                throw new McpException(response.StatusCode switch
                {
                    HttpStatusCode.BadRequest => "AyShort rejected the URL. Check that it is no longer than 2048 characters.",
                    HttpStatusCode.Conflict => "AyShort could not allocate a unique short code.",
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "AyShort denied access to link creation.",
                    _ => $"AyShort returned HTTP {(int)response.StatusCode}. Link creation could not be confirmed."
                });
            }

            var link = await response.Content.ReadFromJsonAsync<CreatedShortLink>(cancellationToken);
            if (link is null || string.IsNullOrWhiteSpace(link.Code)
                || !Uri.TryCreate(link.ShortUrl, UriKind.Absolute, out var shortUrl)
                || shortUrl.Scheme is not ("http" or "https"))
            {
                throw new McpException("AyShort returned incomplete link information.");
            }

            return link;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new McpException("The AyShort API timed out. Link creation could not be confirmed.");
        }
        catch (HttpRequestException)
        {
            throw new McpException("The AyShort API could not be reached or the connection was interrupted. Link creation could not be confirmed.");
        }
        catch (JsonException)
        {
            throw new McpException("AyShort returned invalid link information.");
        }
    }

    public async Task<LinkStatistics> GetLinkStatsAsync(string code, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync($"/links/{Uri.EscapeDataString(code)}/stats", cancellationToken);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new McpException(response.StatusCode switch
                {
                    HttpStatusCode.BadRequest => "AyShort rejected the short code. Use 3–20 letters, digits, underscores, or hyphens.",
                    HttpStatusCode.NotFound => "No AyShort link was found for that code.",
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "AyShort denied access to link statistics.",
                    _ => $"AyShort returned HTTP {(int)response.StatusCode}. Link statistics could not be loaded."
                });
            }

            var stats = await response.Content.ReadFromJsonAsync<StatsResponse>(cancellationToken);
            if (stats is null || stats.Clicks < 0)
                throw new McpException("AyShort returned invalid link statistics.");

            return new LinkStatistics(code, stats.CreatedAt, stats.Clicks, stats.LastAccess, stats.Expiration);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new McpException("The AyShort API timed out while loading link statistics.");
        }
        catch (HttpRequestException)
        {
            throw new McpException("The AyShort API could not be reached or the connection was interrupted. Link statistics could not be loaded.");
        }
        catch (JsonException)
        {
            throw new McpException("AyShort returned invalid link statistics.");
        }
    }

    private sealed record StatsResponse(
        [property: JsonRequired] DateTimeOffset CreatedAt,
        [property: JsonRequired] int Clicks,
        DateTimeOffset? LastAccess,
        DateTimeOffset? Expiration);
}

public sealed record CreatedShortLink(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("shortUrl")] string ShortUrl);

public sealed record LinkStatistics(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("clicks")] int Clicks,
    [property: JsonPropertyName("lastAccess"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] DateTimeOffset? LastAccess,
    [property: JsonPropertyName("expiration"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] DateTimeOffset? Expiration);
