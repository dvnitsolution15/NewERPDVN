using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.WhatsApp.Application.Services;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DVN.EOS.Web.Infrastructure.Services;

/// <summary>
/// Sends messages via Meta WhatsApp Business Cloud API.
/// Phone Number ID: 1068515206354140
/// API Version: v25.0
/// </summary>
public class WhatsAppSenderService(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<WhatsAppSenderService> logger) : IWhatsAppSenderService
{
    private string GetApiVersion() => config["WhatsApp:GraphApiVersion"] ?? "v25.0";
    private string GetPhoneNumberId() => config["WhatsApp:PhoneNumberId"] ?? throw new InvalidOperationException("WhatsApp:PhoneNumberId not configured");
    private string GetAccessToken() => config["WhatsApp:AccessToken"] ?? throw new InvalidOperationException("WhatsApp:AccessToken not configured");

    private string BuildUrl() => $"https://graph.facebook.com/{GetApiVersion()}/{GetPhoneNumberId()}/messages";

    public async Task<(bool Success, string? MetaMessageId, string? ErrorMessage)> SendTextAsync(
        string toPhone, string text, TenantId tenantId, CancellationToken ct = default)
    {
        // Strip + for Meta API (sends as 919769960163 not +919769960163)
        var to = toPhone.TrimStart('+');

        var payload = new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to,
            type = "text",
            text = new { preview_url = false, body = text }
        };

        return await PostToMetaAsync(payload, ct);
    }

    public async Task<(bool Success, string? MetaMessageId, string? ErrorMessage)> SendTemplateAsync(
        string toPhone, string templateName, string languageCode,
        IEnumerable<string> bodyVariables, TenantId tenantId, CancellationToken ct = default)
    {
        var to = toPhone.TrimStart('+');
        var variables = bodyVariables.ToList();

        var components = variables.Count > 0
            ? new object[] { new { type = "body", parameters = variables.Select(v => new { type = "text", text = v }).ToArray() } }
            : Array.Empty<object>();

        var payload = new
        {
            messaging_product = "whatsapp",
            to,
            type = "template",
            template = new { name = templateName, language = new { code = languageCode }, components }
        };

        return await PostToMetaAsync(payload, ct);
    }

    public async Task<bool> MarkMessageReadAsync(string metaMessageId, TenantId tenantId, CancellationToken ct = default)
    {
        var payload = new { messaging_product = "whatsapp", status = "read", message_id = metaMessageId };
        var (success, _, _) = await PostToMetaAsync(payload, ct);
        return success;
    }

    private async Task<(bool Success, string? MetaMessageId, string? ErrorMessage)> PostToMetaAsync(object payload, CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("WhatsApp");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GetAccessToken());

            var url = BuildUrl();
            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            logger.LogInformation("Sending to Meta API: {Url} — {Preview}", url, json.Length > 200 ? json[..200] : json);

            var response = await client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"), ct);
            var responseBody = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Meta API error {Code}: {Body}", response.StatusCode, responseBody);
                return (false, null, $"HTTP {(int)response.StatusCode}: {responseBody}");
            }

            var doc = System.Text.Json.JsonDocument.Parse(responseBody);
            var messageId = doc.RootElement.GetProperty("messages")[0].GetProperty("id").GetString();
            logger.LogInformation("Message sent OK. Meta WAMID: {MsgId}", messageId);
            return (true, messageId, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "WhatsApp send exception");
            return (false, null, ex.Message);
        }
    }
}