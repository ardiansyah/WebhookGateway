using System.Threading;
using System.Threading.Tasks;

namespace WebhookGateway.Domain;

public interface IInboundWebhookPublisher
{
    Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default) where T : IntegrationEvent;
}
