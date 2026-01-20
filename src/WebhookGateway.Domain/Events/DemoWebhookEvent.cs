using System;

namespace WebhookGateway.Domain.Events;

public class DemoWebhookEvent : IntegrationEvent
{
    public string Event { get; init; } = string.Empty;
    public string RawData { get; init; } = string.Empty;
}
