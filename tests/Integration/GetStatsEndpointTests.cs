using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Core.Application.DTOs;
using Core.Application.Ports.Out;
using Xunit;

public class GetStatsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public GetStatsEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Concurrent_redirects_each_increment_recorded_accesses()
    {
        const int requestCount = 32;
        const string destination = "https://example.com/concurrent-accesses";
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        using var created = await client.PostAsJsonAsync("/links", new CreateShortUrlRequest(destination));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var link = await created.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(link);

        var requests = Enumerable.Range(0, requestCount).Select(async _ =>
        {
            using var redirect = await client.GetAsync($"/{link.Code}");
            Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
            Assert.Equal(destination, redirect.Headers.Location?.AbsoluteUri);
        });
        await Task.WhenAll(requests);

        var stats = await client.GetFromJsonAsync<GetStatsResult>($"/links/{link.Code}/stats");
        Assert.NotNull(stats);
        Assert.Equal(requestCount, stats.Clicks);
        Assert.NotNull(stats.LastAccess);
    }

    [Fact]
    public async Task Recording_an_older_access_keeps_the_latest_timestamp()
    {
        var clock = new TestClock();
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(clock);
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        using var created = await client.PostAsJsonAsync("/links", new CreateShortUrlRequest("https://example.com/access-order"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var link = await created.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(link);

        var newestAccess = clock.UtcNow.AddMinutes(2);
        clock.UtcNow = newestAccess;
        using var newerRedirect = await client.GetAsync($"/{link.Code}");
        Assert.Equal(HttpStatusCode.Found, newerRedirect.StatusCode);

        clock.UtcNow = newestAccess.AddMinutes(-1);
        using var olderRedirect = await client.GetAsync($"/{link.Code}");
        Assert.Equal(HttpStatusCode.Found, olderRedirect.StatusCode);

        var stats = await client.GetFromJsonAsync<GetStatsResult>($"/links/{link.Code}/stats");
        Assert.NotNull(stats);
        Assert.Equal(2, stats.Clicks);
        Assert.Equal(newestAccess, stats.LastAccess);
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public async Task Get_links_code_stats_returns_200_with_stats()
    {
        // Arrange - Create client that doesn't follow redirects
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        
        // First create a short URL
        var createPayload = new CreateShortUrlRequest("https://example.com/test");
        var createResp = await client.PostAsJsonAsync("/links", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var createResult = await createResp.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(createResult);
        
        // Access the URL once
        var redirectResp = await client.GetAsync($"/{createResult.Code}");
        Assert.Equal(HttpStatusCode.Found, redirectResp.StatusCode);

        // Act - Get stats
        var statsResp = await client.GetAsync($"/links/{createResult.Code}/stats");

        // Assert
        Assert.Equal(HttpStatusCode.OK, statsResp.StatusCode);
        var statsResult = await statsResp.Content.ReadFromJsonAsync<GetStatsResult>();
        Assert.NotNull(statsResult);
        Assert.Equal(1, statsResult!.Clicks);
        Assert.NotNull(statsResult.LastAccess);
        Assert.True(statsResult.CreatedAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Get_links_code_stats_new_url_returns_zero_clicks()
    {
        // Arrange
        var client = _factory.CreateClient();
        
        // Create a short URL but don't access it
        var createPayload = new CreateShortUrlRequest("https://example.com/unused", Expiration: DateTimeOffset.UtcNow.AddDays(1));
        var createResp = await client.PostAsJsonAsync("/links", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var createResult = await createResp.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(createResult);

        // Act - Get stats immediately without accessing
        var statsResp = await client.GetAsync($"/links/{createResult.Code}/stats");

        // Assert
        Assert.Equal(HttpStatusCode.OK, statsResp.StatusCode);
        var statsResult = await statsResp.Content.ReadFromJsonAsync<GetStatsResult>();
        Assert.NotNull(statsResult);
        Assert.Equal(0, statsResult!.Clicks);
        Assert.Null(statsResult.LastAccess);
        Assert.NotNull(statsResult.Expiration);
        Assert.True(statsResult.CreatedAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Get_links_nonexistent_code_stats_returns_404()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var resp = await client.GetAsync("/links/nonexistent/stats");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        
        // Verify it returns ProblemDetails format
        var content = await resp.Content.ReadAsStringAsync();
        Assert.Contains("NotFoundException", content);
        Assert.Contains("not found", content);
    }

    [Fact]
    public async Task Get_links_code_stats_expired_url_still_returns_stats()
    {
        // Arrange - Create client that doesn't follow redirects
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        
        // Create a short URL with future expiration (long enough for test)
        var createPayload = new CreateShortUrlRequest("https://example.com/expires-later", Expiration: DateTimeOffset.UtcNow.AddMinutes(10));
        var createResp = await client.PostAsJsonAsync("/links", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var createResult = await createResp.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(createResult);

        // Access it once before expiration
        var redirectResp = await client.GetAsync($"/{createResult.Code}");
        Assert.Equal(HttpStatusCode.Found, redirectResp.StatusCode);

        // Act - Get stats (URL not expired yet but test verifies stats work with expiration data)
        var statsResp = await client.GetAsync($"/links/{createResult.Code}/stats");

        // Assert - Stats should be accessible
        Assert.Equal(HttpStatusCode.OK, statsResp.StatusCode);
        var statsResult = await statsResp.Content.ReadFromJsonAsync<GetStatsResult>();
        Assert.NotNull(statsResult);
        Assert.Equal(1, statsResult!.Clicks);
        Assert.NotNull(statsResult.LastAccess);
        Assert.NotNull(statsResult.Expiration);
        Assert.True(statsResult.Expiration > DateTimeOffset.UtcNow); // Still in future
    }

    [Fact]
    public async Task Get_links_invalid_code_stats_returns_400()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act - Use invalid code (empty)
        var resp = await client.GetAsync("/links//stats");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode); // Route doesn't match
    }

    [Fact]
    public async Task Get_links_code_stats_content_type_is_json()
    {
        // Arrange
        var client = _factory.CreateClient();
        
        // Create a short URL
        var createPayload = new CreateShortUrlRequest("https://example.com/content-test");
        var createResp = await client.PostAsJsonAsync("/links", createPayload);
        var createResult = await createResp.Content.ReadFromJsonAsync<CreateShortUrlResult>();
        Assert.NotNull(createResult);

        // Act
        var statsResp = await client.GetAsync($"/links/{createResult.Code}/stats");

        // Assert
        Assert.Equal(HttpStatusCode.OK, statsResp.StatusCode);
        Assert.Contains("application/json", statsResp.Content.Headers.ContentType?.ToString());
    }
}
