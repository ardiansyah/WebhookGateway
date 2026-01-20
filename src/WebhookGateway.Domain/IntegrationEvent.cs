using System;

namespace WebhookGateway.Domain;

/// <summary>
/// Base class for all integration events published by the webhook gateway.
/// </summary>
public abstract class IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}
