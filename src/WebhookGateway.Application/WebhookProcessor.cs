using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WebhookGateway.Application.Common.Interfaces;
using WebhookGateway.Domain;

namespace WebhookGateway.Application;

public class WebhookProcessor(
    IEnumerable<IWebhookProviderAdapter> adapters,
    IRawWebhookRepository repository,
    IInboundWebhookPublisher publisher,
    IIdempotencyGuard idempotencyGuard,
    ILogger<WebhookProcessor> logger)
{
    public async Task<ProcessResult> ProcessAsync(
        string providerName,
        string payload,
        IHeaderDictionary headers,
        CancellationToken cancellationToken = default)
    {
        var adapter = adapters.FirstOrDefault(a => a.ProviderName.Equals(providerName, StringComparison.OrdinalIgnoreCase));
        if (adapter == null)
        {
            logger.LogWarning("Unknown provider: {Provider}", providerName);
            return ProcessResult.Failed("Unknown provider");
        }

        if (!await adapter.ValidateSignatureAsync(payload, headers))
        {
            logger.LogWarning("Invalid signature for provider: {Provider}", providerName);
            return ProcessResult.InvalidSignature();
        }

        var idempotencyKey = adapter.ExtractIdempotencyKey(payload);
        if (await idempotencyGuard.IsDuplicateAsync(providerName, idempotencyKey, cancellationToken))
        {
            logger.LogInformation("Duplicate event detected (Redis): {Provider}-{Key}", providerName, idempotencyKey);
            return ProcessResult.Success(duplicate: true);
        }

        RawWebhookEvent rawEvent;
        var existingEvent = await repository.GetAsync(providerName, idempotencyKey, cancellationToken);
        
        if (existingEvent != null)
        {
            if (existingEvent.Status == WebhookStatus.Processed)
            {
                logger.LogInformation("Duplicate event detected (DB): {Provider}-{Key}", providerName, idempotencyKey);
                await idempotencyGuard.MarkAsProcessedAsync(providerName, idempotencyKey, cancellationToken);
                return ProcessResult.Success(duplicate: true);
            }
            
            logger.LogInformation("Retrying existing webhook: {Provider}-{Key} (Status: {Status})", providerName, idempotencyKey, existingEvent.Status);
            rawEvent = existingEvent;
        }
        else
        {
            rawEvent = new RawWebhookEvent
            {
                Provider = providerName,
                Headers = JsonSerializer.Serialize(headers.ToDictionary(h => h.Key, h => h.Value.ToString())),
                Payload = payload,
                IdempotencyKey = idempotencyKey,
                Status = WebhookStatus.Received,
                ReceivedAt = DateTimeOffset.UtcNow
            };
            await repository.AddAsync(rawEvent, cancellationToken);
        }

        try
        {
            var integrationEvent = adapter.NormalizePayload(payload);
            await publisher.PublishAsync(integrationEvent, cancellationToken);
            
            rawEvent.Status = WebhookStatus.Processed;
            rawEvent.ErrorMessage = null;
            
            await idempotencyGuard.MarkAsProcessedAsync(providerName, idempotencyKey, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process webhook");
            rawEvent.Status = WebhookStatus.Failed;
            rawEvent.ErrorMessage = ex.Message;
        }
        
        await repository.UpdateAsync(rawEvent, cancellationToken);

        return rawEvent.Status == WebhookStatus.Failed ? ProcessResult.Failed(rawEvent.ErrorMessage ?? string.Empty) : ProcessResult.Success();
    }
}

public class ProcessResult
{
    public bool IsSuccess { get; }
    public bool IsDuplicate { get; }
    public bool IsInvalidSignature { get; }
    public string? ErrorMessage { get; }

    private ProcessResult(bool isSuccess, bool isDuplicate, bool isInvalidSignature, string? errorMessage)
    {
        IsSuccess = isSuccess;
        IsDuplicate = isDuplicate;
        IsInvalidSignature = isInvalidSignature;
        ErrorMessage = errorMessage;
    }

    public static ProcessResult Success(bool duplicate = false) => new(true, duplicate, false, null);
    public static ProcessResult InvalidSignature() => new(false, false, true, "Invalid Signature");
    public static ProcessResult Failed(string message) => new(false, false, false, message);
}
