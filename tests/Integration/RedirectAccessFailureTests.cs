using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Adapters.Out.Persistence.InMemory;
using Adapters.Out.Persistence.Sql;
using Core.Application.DTOs;
using Core.Application.Ports.Out;
using Core.Domain.Entities;
using Core.Domain.Exceptions;
using Core.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

public class RedirectAccessFailureTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Redirect_returns_302_and_logs_warning_when_recording_fails(bool cacheHit)
    {
        const string destination = "https://example.com/redirect-when-recording-fails";
        var cache = new InMemoryCacheStore();
        var logger = new RecordingLogger();
        using var testFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICacheStore>();
            services.AddSingleton<ICacheStore>(cache);
            services.RemoveAll<IShortUrlRepository>();
            services.AddScoped<SqlShortUrlRepository>();
            services.AddScoped<IShortUrlRepository, FailingAccessRepository>();
            services.AddSingleton<ILogger<Program>>(logger);
        }));
        using var client = testFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var scope = testFactory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<SqlShortUrlRepository>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var code = ShortCode.Create(Guid.NewGuid().ToString("N")[..12]);
        await repo.AddAsync(ShortUrl.Create(code, OriginalUrl.Create(destination), null, clock));
        if (cacheHit)
            await cache.SetAsync(code.Value, destination);

        using var redirect = await client.GetAsync($"/{code.Value}");

        Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
        Assert.Equal(destination, redirect.Headers.Location?.AbsoluteUri);
        var stats = await client.GetFromJsonAsync<GetStatsResult>($"/links/{code.Value}/stats");
        Assert.NotNull(stats);
        Assert.Equal(0, stats.Clicks);
        Assert.Null(stats.LastAccess);
        var warning = Assert.Single(logger.Warnings, warning => warning.Message.StartsWith("Redirect access could not be recorded."));
        Assert.DoesNotContain("private database details", warning.Message);
        Assert.Null(warning.Exception);
    }

    private sealed class FailingAccessRepository(SqlShortUrlRepository inner) : IShortUrlRepository
    {
        public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) => inner.CodeExistsAsync(code, ct);
        public Task AddAsync(ShortUrl link, CancellationToken ct = default) => inner.AddAsync(link, ct);
        public Task<ShortUrl?> GetByCodeAsync(string code, CancellationToken ct = default) => inner.GetByCodeAsync(code, ct);
        public Task RecordAccessAsync(string code, DateTimeOffset accessedAt, CancellationToken ct = default)
            => Task.FromException(new InfrastructureException("Simulated write failure with private database details"));
    }

    private sealed class RecordingLogger : ILogger<Program>
    {
        public ConcurrentQueue<(string Message, Exception? Exception)> Warnings { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                Warnings.Enqueue((formatter(state, exception), exception));
        }
    }
}
