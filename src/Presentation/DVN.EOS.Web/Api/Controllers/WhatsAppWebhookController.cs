using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.WhatsApp.Application.DTOs;
using DVN.EOS.WhatsApp.Application.Services;
using DVN.EOS.WhatsApp.Domain;
using DVN.EOS.Web.Infrastructure.Hubs;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace DVN.EOS.Web.Api.Controllers;

[ApiController]
[Route("api/webhook/whatsapp")]
[AllowAnonymous]
public class WhatsAppWebhookController(
    IWhatsAppRepository waRepo,
    IWhatsAppSenderService waSender,
    IAIReplyService aiService,
    WhatsAppHubNotifier hubNotifier,
    IServiceScopeFactory scopeFactory,
    EosDbContext db,
    IConfiguration config,
    ILogger<WhatsAppWebhookController> logger) : ControllerBase
{
    // GET: Webhook verification (Meta sends challenge)
    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.challenge")] string? challenge,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken)
    {
        var expectedToken = config["WhatsApp:VerifyToken"] ?? "my_verify_token_123";
        logger.LogInformation("Webhook verify: mode={Mode}, token={Token}", mode, verifyToken);

        if (mode == "subscribe" && verifyToken == expectedToken && challenge is not null)
        {
            logger.LogInformation("Webhook verified OK");
            return Content(challenge); // Return as plain text
        }
        return StatusCode(403, "Verification failed");
    }

    // POST: Receive all webhook events
    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        Request.EnableBuffering();
        var body = await new StreamReader(Request.Body).ReadToEndAsync(ct);
        Request.Body.Position = 0;

        logger.LogInformation("WA Webhook: {Preview}", body.Length > 300 ? body[..300] + "..." : body);

        if (!ValidateSignature(body)) return Unauthorized();

        try
        {
            var json = JsonNode.Parse(body);
            if (json?["object"]?.GetValue<string>() != "whatsapp_business_account") return Ok();

            foreach (var entry in json["entry"]?.AsArray() ?? new JsonArray())
            {
                foreach (var change in entry?["changes"]?.AsArray() ?? new JsonArray())
                {
                    if (change?["field"]?.GetValue<string>() != "messages") continue;
                    var value = change["value"];
                    if (value is null) continue;

                    // Incoming messages from customers
                    foreach (var msg in value["messages"]?.AsArray() ?? new JsonArray())
                        await ProcessIncomingAsync(msg!, value["contacts"]?.AsArray(), ct);

                    // Status updates: sent/delivered/read/failed
                    foreach (var status in value["statuses"]?.AsArray() ?? new JsonArray())
                        await ProcessStatusAsync(status!, ct);
                }
            }
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Webhook error");
            return Ok(); // Always 200 to Meta
        }
    }

    private async Task ProcessIncomingAsync(JsonNode msg, JsonArray? contacts, CancellationToken ct)
    {
        var from = msg["from"]?.GetValue<string>();
        var msgId = msg["id"]?.GetValue<string>();
        var msgType = msg["type"]?.GetValue<string>() ?? "text";

        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(msgId)) return;

        // Meta sends without + — add it for E.164
        var phone = from.StartsWith("+") ? from : "+" + from;

        // Match contact name by wa_id
        var profileName = contacts?.FirstOrDefault(c => c?["wa_id"]?.GetValue<string>() == from)
                                   ?["profile"]?["name"]?.GetValue<string>();

        // Parse content by type
        string? text = null;
        MessageType type;

        switch (msgType)
        {
            case "text":   text = msg["text"]?["body"]?.GetValue<string>(); type = MessageType.Text; break;
            case "image":  text = msg["image"]?["caption"]?.GetValue<string>() ?? "[Image]"; type = MessageType.Image; break;
            case "audio":  text = "[Voice Message]"; type = MessageType.Audio; break;
            case "video":  text = msg["video"]?["caption"]?.GetValue<string>() ?? "[Video]"; type = MessageType.Video; break;
            case "document": text = msg["document"]?["filename"]?.GetValue<string>() ?? "[Document]"; type = MessageType.Document; break;
            case "location":
                var lat = msg["location"]?["latitude"]; var lng = msg["location"]?["longitude"];
                text = $"[Location: {lat}, {lng}]"; type = MessageType.Location; break;
            default: text = $"[{msgType}]"; type = MessageType.Text; break;
        }

        logger.LogInformation("Incoming WA msg from {Phone}: {Text}", phone, text?.Length > 80 ? text[..80] : text);

        var tenantId = await GetTenantIdAsync(ct);
        var sys = UserId.System;

        var contact = await waRepo.GetOrCreateContactAsync(phone, profileName, tenantId, sys, ct);
        contact.RecordMessageReceived(); contact.UpdateLastSeen();
        await waRepo.SaveContactAsync(contact, ct);

        var conv = await waRepo.GetConversationByPhoneAsync(phone, tenantId, ct);
        if (conv is null) conv = WhatsAppConversation.Create(tenantId, contact.Id, phone, sys);
        else conv.MessageReceived();
        await waRepo.SaveConversationAsync(conv, ct);

        var message = WhatsAppMessage.CreateIncoming(tenantId, conv.Id, contact.Id, phone, msgId, type, text, null, null, null, sys);
        await waRepo.SaveMessageAsync(message, ct);

        // Send read receipt back to customer
        _ = waSender.MarkMessageReadAsync(msgId, tenantId, ct);

        // Push to admin chat via SignalR
        await hubNotifier.NotifyNewMessage(
            tenantId.Value.ToString(),
            new ConversationDto(conv.Id, conv.ContactId, phone, contact.DisplayName, conv.Status.ToString(), conv.Tag.ToString(), conv.UnreadCount, conv.LastMessageAt, text, conv.IsWithin24HourWindow, conv.WindowExpiresAt, null, contact.LinkedCustomerId),
            new MessageDto(message.Id, conv.Id, phone, "Incoming", type.ToString(), "Received", text, null, null, false, null, null, msgId, null, message.CreatedAt, null, null, null, null));

        // Generate AI reply in a fresh DI scope — the request scope is disposed when
        // the webhook returns 200, so scoped services (DbContext, waRepo) must be
        // resolved from a new scope to avoid ObjectDisposedException.
        var capturedConvId   = conv.Id;
        var capturedContactId= contact.Id;
        var capturedPhone    = phone;
        var capturedText     = text ?? $"[{msgType}]";
        var capturedTenantId = tenantId;
        _ = Task.Run(async () =>
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var bgRepo     = scope.ServiceProvider.GetRequiredService<IWhatsAppRepository>();
            var bgAI       = scope.ServiceProvider.GetRequiredService<IAIReplyService>();
            var bgNotifier = scope.ServiceProvider.GetRequiredService<WhatsAppHubNotifier>();
            try
            {
                var history = await bgRepo.GetConversationContextAsync(capturedConvId, capturedTenantId, 10, CancellationToken.None);
                var (reply, inTok, outTok, model) = await bgAI.GenerateReplyAsync(capturedText, history, null, capturedTenantId, CancellationToken.None);
                if (string.IsNullOrWhiteSpace(reply)) return;

                var draft = WhatsAppMessage.CreateAIDraft(capturedTenantId, capturedConvId, capturedContactId, capturedPhone, reply, string.Join("\n", history), model, inTok, outTok, UserId.System);
                await bgRepo.SaveMessageAsync(draft, CancellationToken.None);

                await bgNotifier.NotifyDraftReady(capturedTenantId.Value.ToString(), capturedConvId,
                    new MessageDto(draft.Id, capturedConvId, capturedPhone, "Outgoing", "Text", "Draft", reply, null, null, true, model, null, null, null, draft.CreatedAt, null, null, null, null));

                logger.LogInformation("AI draft ready for {Phone} [Model={Model}, Tokens={Tok}]", capturedPhone, model, inTok + outTok);
            }
            catch (Exception ex) { logger.LogError(ex, "AI draft failed for conv {ConvId}", capturedConvId); }
        });
    }

    private async Task ProcessStatusAsync(JsonNode status, CancellationToken ct)
    {
        var metaId = status["id"]?.GetValue<string>();
        var statusVal = status["status"]?.GetValue<string>();

        if (string.IsNullOrEmpty(metaId) || string.IsNullOrEmpty(statusVal)) return;
        logger.LogInformation("Status update: {MetaId} → {Status}", metaId, statusVal);

        var tenantId = await GetTenantIdAsync(ct);
        var msg = await waRepo.GetMessageByMetaIdAsync(metaId, tenantId, ct);
        if (msg is null) return;

        switch (statusVal)
        {
            case "sent": msg.MarkSent(metaId, UserId.System); break;
            case "delivered": msg.MarkDelivered(); break;
            case "read": msg.MarkRead(); break;
            case "failed":
                var errCode = status["errors"]?[0]?["code"]?.GetValue<int>();
                var errTitle = status["errors"]?[0]?["title"]?.GetValue<string>();
                var errDetail = status["errors"]?[0]?["error_data"]?["details"]?.GetValue<string>();
                var errMsg = $"Code {errCode}: {errTitle}. {errDetail}";

                if (errCode == 131047) // 24-hour window expired
                {
                    logger.LogWarning("24h window expired for {RecipientId}", status["recipient_id"]?.GetValue<string>());
                    var recipPhone = "+" + status["recipient_id"]?.GetValue<string>();
                    var conv = await waRepo.GetConversationByPhoneAsync(recipPhone, tenantId, ct);
                    if (conv is not null) { conv.CheckWindowExpiry(); await waRepo.SaveConversationAsync(conv, ct); }
                }

                msg.MarkFailed(errMsg, UserId.System);
                break;
        }

        await waRepo.SaveMessageAsync(msg, ct);
        await hubNotifier.NotifyMessageStatusUpdate(tenantId.Value.ToString(), msg.Id, msg.Status.ToString(), metaId);
    }

    private bool ValidateSignature(string body)
    {
        var appSecret = config["WhatsApp:AppSecret"];
        if (string.IsNullOrEmpty(appSecret)) return true; // Dev: skip validation

        if (!Request.Headers.TryGetValue("X-Hub-Signature-256", out var sig)) return false;
        var expected = Convert.ToHexString(new HMACSHA256(Encoding.UTF8.GetBytes(appSecret))
            .ComputeHash(Encoding.UTF8.GetBytes(body)));
        return expected.Equals(sig.ToString().Replace("sha256=", ""), StringComparison.OrdinalIgnoreCase);
    }

    private TenantId? _tenantId;
    private async Task<TenantId> GetTenantIdAsync(CancellationToken ct)
    {
        if (_tenantId is not null) return _tenantId;
        var cfg = config["WhatsApp:DefaultTenantId"];
        if (!string.IsNullOrEmpty(cfg) && Guid.TryParse(cfg, out var g)) { _tenantId = new TenantId(g); return _tenantId; }
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.IsActive, ct);
        _tenantId = tenant is not null ? new TenantId(tenant.Id) : TenantId.Empty;
        return _tenantId;
    }
}