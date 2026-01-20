using System;

namespace WebhookGateway.Domain;

public class RawWebhookEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Provider { get; set; } = string.Empty;
    public string Headers { get; set; } = "{}"; // JSON
    public string Payload { get; set; } = string.Empty; // JSON
    public string? IdempotencyKey { get; set; }
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
    
    public WebhookStatus Status { get; set; } = WebhookStatus.Received;
    public string? ErrorMessage { get; set; }
}

public enum WebhookStatus
{
    Received,
    Processed,
    Failed
}
