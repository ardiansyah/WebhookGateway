using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WebhookGateway.Domain;

namespace WebhookGateway.Infrastructure.Persistence;

public class EfRawWebhookRepository(WebhookDbContext context) : IRawWebhookRepository
{
    public async Task AddAsync(RawWebhookEvent webhookEvent, CancellationToken cancellationToken = default)
    {
        await context.RawWebhookEvents.AddAsync(webhookEvent, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(RawWebhookEvent webhookEvent, CancellationToken cancellationToken = default)
    {
        context.RawWebhookEvents.Update(webhookEvent);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<RawWebhookEvent?> GetAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return context.RawWebhookEvents
            .FirstOrDefaultAsync(e => e.Provider == provider && e.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public Task<bool> ExistsAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return context.RawWebhookEvents
            .AnyAsync(e => e.Provider == provider && e.IdempotencyKey == idempotencyKey, cancellationToken);
    }
}
