using System;
using System.Threading;
using System.Threading.Tasks;

namespace WebhookGateway.Domain;

public interface IRawWebhookRepository
{
    Task AddAsync(RawWebhookEvent webhookEvent, CancellationToken cancellationToken = default);
    Task UpdateAsync(RawWebhookEvent webhookEvent, CancellationToken cancellationToken = default);
    Task<RawWebhookEvent?> GetAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default);
}
