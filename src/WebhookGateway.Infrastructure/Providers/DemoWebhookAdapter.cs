using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using WebhookGateway.Application.Common.Interfaces;
using WebhookGateway.Domain;
using WebhookGateway.Domain.Events;

namespace WebhookGateway.Infrastructure.Providers;

public class DemoWebhookAdapter : IWebhookProviderAdapter
{
    public string ProviderName => "demo";

    public Task<bool> ValidateSignatureAsync(string payload, IHeaderDictionary headers)
    {
        return Task.FromResult(true);
    }

    public IntegrationEvent NormalizePayload(string payload)
    {
        return new DemoWebhookEvent { Event = "DemoEvent", RawData = payload };
    }

    public string ExtractIdempotencyKey(string payload)
    {
        return payload.GetHashCode().ToString();
    }
}
