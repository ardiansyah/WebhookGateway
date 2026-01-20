using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using WebhookGateway.Application;

namespace WebhookGateway.Api.Controllers;

[ApiController]
[Route("api/webhooks")]
public class WebhooksController(WebhookProcessor processor) : ControllerBase
{
    [HttpPost("{provider}")]
    public async Task<IActionResult> ReceiveWebhook(string provider)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();
        
        var result = await processor.ProcessAsync(provider, payload, Request.Headers);

        if (result.IsSuccess)
        {
            return Ok();
        }

        if (result.IsInvalidSignature)
        {
            return Unauthorized("Invalid signature"); // Or Forbidden, or generic 400 to mask security
        }

        return StatusCode(500, result.ErrorMessage);
    }
}
