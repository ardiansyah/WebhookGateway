using System.Threading;
using System.Threading.Tasks;

namespace WebhookGateway.Application.Common.Interfaces;

public interface IIdempotencyGuard
{
    Task<bool> IsDuplicateAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default);
    Task MarkAsProcessedAsync(string provider, string idempotencyKey, CancellationToken cancellationToken = default);
}
