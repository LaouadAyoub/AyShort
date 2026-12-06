using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Core.Application.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

public sealed class HostedMcpTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Hosted_tool_shares_rest_statistics_and_restricts_lookup_to_the_public_demo()
    {
        const string destination = "https://example.com/hosted-mcp-demo";
        var code = Guid.NewGuid().ToString("N")[..12];
        using var configured = factory.WithWebHostBuilder(builder => builder.UseSetting("Mcp:PublicStatsCode", code));
        using var client = configured.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/event-stream");

        using var reserved = await client.PostAsJsonAsync("/links", new CreateShortUrlRequest(destination, "Mcp"));
        Assert.Equal(HttpStatusCode.Conflict, reserved.StatusCode);
        using var created = await client.PostAsJsonAsync("/links", new CreateShortUrlRequest(destination, code));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var other = await client.PostAsJsonAsync("/links", new CreateShortUrlRequest("https://example.com/other-link"));
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
        var otherLink = await other.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(otherLink);

        using var wrongOrigin = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = JsonContent.Create(Initialize()) };
        wrongOrigin.Headers.Add("Origin", "https://example.com");
        using var rejectedOrigin = await client.SendAsync(wrongOrigin);
        Assert.Equal(HttpStatusCode.Forbidden, rejectedOrigin.StatusCode);

        var initialized = await SendAsync(client, Initialize());
        client.DefaultRequestHeaders.Add("MCP-Protocol-Version", initialized["result"]!["protocolVersion"]!.GetValue<string>());
        using var notification = await client.PostAsJsonAsync("/mcp", new { jsonrpc = "2.0", method = "notifications/initialized" });
        Assert.Equal(HttpStatusCode.Accepted, notification.StatusCode);

        var list = await SendAsync(client, new { jsonrpc = "2.0", id = 2, method = "tools/list" });
        var tool = Assert.Single(list["result"]!["tools"]!.AsArray());
        Assert.Equal("get_link_stats", tool!["name"]!.GetValue<string>());
        Assert.True(tool["annotations"]!["readOnlyHint"]!.GetValue<bool>());
        Assert.Contains(tool["inputSchema"]!["required"]!.AsArray(), field => field?.GetValue<string>() == "code");

        var before = (await CallStatsAsync(client, code, 3))["structuredContent"]!.AsObject();
        Assert.Equal(0, before["clicks"]!.GetValue<int>());
        Assert.True(before.ContainsKey("lastAccess"));
        Assert.Null(before["lastAccess"]);
        Assert.True(before.ContainsKey("expiration"));
        Assert.Null(before["expiration"]);

        using var redirect = await client.GetAsync($"/{code}");
        Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
        Assert.Equal(destination, redirect.Headers.Location?.AbsoluteUri);

        var after = (await CallStatsAsync(client, code, 4))["structuredContent"]!;
        var rest = await client.GetFromJsonAsync<GetStatsResult>($"/links/{code}/stats");
        Assert.NotNull(rest);
        Assert.Equal(code, after["code"]!.GetValue<string>());
        Assert.Equal(1, rest.Clicks);
        Assert.Equal(rest.Clicks, after["clicks"]!.GetValue<int>());
        Assert.Equal(rest.CreatedAt, after["createdAt"]!.GetValue<DateTimeOffset>());
        Assert.Equal(rest.LastAccess, after["lastAccess"]!.GetValue<DateTimeOffset>());

        var denied = await CallStatsAsync(client, otherLink.Code, 5);
        Assert.True(denied["isError"]!.GetValue<bool>());
        Assert.Contains("public demo link", denied["content"]![0]!["text"]!.GetValue<string>());
        Assert.Null(denied["structuredContent"]);
    }

    [Fact]
    public async Task Hosted_endpoint_is_disabled_without_a_public_demo_code()
    {
        using var configured = factory.WithWebHostBuilder(builder => builder.UseSetting("Mcp:PublicStatsCode", ""));
        using var client = configured.CreateClient();

        using var response = await client.PostAsJsonAsync("/mcp", Initialize());

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Hosted_rate_limit_does_not_limit_other_api_routes()
    {
        using var configured = factory.WithWebHostBuilder(builder => builder.UseSetting("Mcp:PublicStatsCode", "ayshort-demo"));
        using var client = configured.CreateClient();
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/event-stream");

        for (var i = 0; i < 60; i++)
        {
            using var response = await client.PostAsJsonAsync("/mcp", Initialize());
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync("/mcp", Initialize());
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        using var health = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    private static object Initialize() => new
    {
        jsonrpc = "2.0", id = 1, method = "initialize",
        @params = new { protocolVersion = "2025-11-25", capabilities = new { }, clientInfo = new { name = "AyShort-tests", version = "1.0" } }
    };

    private static async Task<JsonNode> CallStatsAsync(HttpClient client, string code, int id)
        => (await SendAsync(client, new
        {
            jsonrpc = "2.0", id, method = "tools/call",
            @params = new { name = "get_link_stats", arguments = new { code } }
        }))["result"]!;

    private static async Task<JsonNode> SendAsync(HttpClient client, object message)
    {
        using var response = await client.PostAsJsonAsync("/mcp", message);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"HTTP {(int)response.StatusCode}: {body}");

        if (response.Content.Headers.ContentType?.MediaType == "text/event-stream")
            body = Assert.Single(body.Split('\n'), line => line.StartsWith("data: ", StringComparison.Ordinal))[6..];

        return JsonNode.Parse(body)!;
    }
}
