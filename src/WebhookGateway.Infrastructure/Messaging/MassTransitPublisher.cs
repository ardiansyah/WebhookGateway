using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using WebhookGateway.Domain;

namespace WebhookGateway.Infrastructure.Messaging;

public class MassTransitPublisher : IInboundWebhookPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;

    public MassTransitPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public async Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default) where T : IntegrationEvent
    {
        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
    }
}
