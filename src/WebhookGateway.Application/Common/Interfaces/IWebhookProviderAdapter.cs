using Microsoft.AspNetCore.Http; 
using WebhookGateway.Domain;

namespace WebhookGateway.Application.Common.Interfaces;

public interface IWebhookProviderAdapter
{
    string ProviderName { get; }
    Task<bool> ValidateSignatureAsync(string payload, IHeaderDictionary headers);
    IntegrationEvent NormalizePayload(string payload); // Returns integration event
    string ExtractIdempotencyKey(string payload);
}
