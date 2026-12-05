using Core.Application.DTOs;
using Core.Application.Ports.In;
using Core.Application.Ports.Out;
using Core.Domain.Exceptions;
using Core.Domain.ValueObjects;

namespace Core.Application.Services;

public sealed class ResolveShortUrlService(
    ICacheStore cache,
    IShortUrlRepository repo,
    IClock clock,
    ShortUrlOptions options) : IResolveShortUrl
{
    private const string NegativeCacheMarker = "__NOT_FOUND__";
    private const string ExpiredCacheMarker = "__EXPIRED__";

    public async Task<ResolveShortUrlResult> ExecuteAsync(ResolveShortUrlRequest request, CancellationToken ct = default)
    {
        var code = ShortCode.Create(request.Code);

        var cachedUrl = await cache.GetAsync(code.Value, ct);
        if (cachedUrl == NegativeCacheMarker)
            throw new NotFoundException("Short URL not found.");
        if (cachedUrl == ExpiredCacheMarker)
            throw new ExpiredException("Short URL has expired.");

        // A cached destination does not establish that the link still exists or is unexpired.
        var entity = await repo.GetByCodeAsync(code.Value, ct);
        if (entity == null)
        {
            await CacheFailureAsync(code.Value, NegativeCacheMarker, ct);
            throw new NotFoundException("Short URL not found.");
        }

        if (entity.IsExpired(clock))
        {
            await CacheFailureAsync(code.Value, ExpiredCacheMarker, ct);
            throw new ExpiredException("Short URL has expired.");
        }

        var destination = string.IsNullOrEmpty(cachedUrl) ? entity.OriginalUrl.Value : cachedUrl;
        var accessRecorded = await TryRecordAccessAsync(code.Value, ct);

        if (string.IsNullOrEmpty(cachedUrl))
            await cache.SetAsync(code.Value, destination, TimeSpan.FromHours(24), ct);

        return new ResolveShortUrlResult(destination, AccessRecordingFailed: !accessRecorded);
    }

    private Task CacheFailureAsync(string code, string marker, CancellationToken ct)
        => cache.SetAsync(code, marker, TimeSpan.FromSeconds(options.NegativeCacheTtlSeconds), ct);

    private async Task<bool> TryRecordAccessAsync(string code, CancellationToken ct)
    {
        var accessedAt = clock.UtcNow;
        try
        {
            await repo.RecordAccessAsync(code, accessedAt, ct);
            return true;
        }
        catch (Exception ex) when (ex is InfrastructureException or ConflictException)
        {
            ct.ThrowIfCancellationRequested();
            return false;
        }
    }
}
