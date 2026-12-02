using System.Collections.Concurrent;
using Core.Application.Ports.Out;
using Core.Domain.Entities;
using Core.Domain.Exceptions;

namespace Adapters.Out.Persistence.InMemory;

public sealed class InMemoryShortUrlRepository : IShortUrlRepository
{
    private readonly ConcurrentDictionary<string, ShortUrl> _store = new(StringComparer.Ordinal);

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default)
        => Task.FromResult(_store.ContainsKey(code));

    public Task AddAsync(ShortUrl link, CancellationToken ct = default)
    {
        _store.TryAdd(link.Code.Value, link);
        return Task.CompletedTask;
    }

    public Task<ShortUrl?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        _store.TryGetValue(code, out var shortUrl);
        return Task.FromResult(shortUrl);
    }

    public Task RecordAccessAsync(string code, DateTimeOffset accessedAt, CancellationToken ct = default)
    {
        while (_store.TryGetValue(code, out var link))
        {
            ct.ThrowIfCancellationRequested();

            // Replace the whole snapshot only if another request hasn't updated it.
            var updated = link.WithRecordedAccess(accessedAt);
            if (_store.TryUpdate(code, updated, link))
                return Task.CompletedTask;
        }

        throw new ConflictException($"Short URL with code '{code}' no longer exists.");
    }
}
