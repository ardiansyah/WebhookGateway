using System;
using System.Threading;
using System.Threading.Tasks;
using StackExchange.Redis;
using WebhookGateway.Application.Common.Interfaces;

namespace WebhookGateway.Infrastructure.Persistence;

public class RedisIdempotencyGuard(IConnectionMultiplexer redis) : IIdempotencyGuard
{
    private readonly TimeSpan _expiry = TimeSpan.FromDays(1);

    public async Task<bool> IsDuplicateAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        var key = $"idempotency:{provider}:{idempotencyKey}";
        return await db.KeyExistsAsync(key);
    }

    public async Task MarkAsProcessedAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        var key = $"idempotency:{provider}:{idempotencyKey}";
        await db.StringSetAsync(key, "processed", _expiry);
    }
}
