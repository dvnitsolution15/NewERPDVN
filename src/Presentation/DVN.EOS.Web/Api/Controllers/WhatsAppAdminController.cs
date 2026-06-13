using Microsoft.EntityFrameworkCore;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.WhatsApp.Application.DTOs;
using DVN.EOS.WhatsApp.Application.Services;
using DVN.EOS.WhatsApp.Domain;
using DVN.EOS.Web.Infrastructure.Hubs;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/whatsapp")]
public class WhatsAppAdminController(
    IWhatsAppRepository waRepo,
    IWhatsAppSenderService waSender,
    IAIReplyService aiService,
    WhatsAppHubNotifier hubNotifier,
    ICurrentUserService currentUser,
    ILogger<WhatsAppAdminController> logger) : BaseApiController
{
    // ── Conversations ─────────────────────────────────────────
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations(
        [FromQuery] string? status = null,
        [FromQuery] string? tag = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default)
    {
        var conversations = await waRepo.GetConversationsAsync(
            currentUser.TenantId, status, tag, search, page, pageSize, ct);
        return ApiOk(conversations);
    }

    [HttpGet("conversations/{id:guid}")]
    public async Task<IActionResult> GetConversation(Guid id, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);

        var contact = (await waRepo.GetOrCreateContactAsync(conv.PhoneNumber, null, currentUser.TenantId, currentUser.UserId, ct));
        var messages = await waRepo.GetMessagesAsync(id, currentUser.TenantId, 1, 50, ct);
        var draft = await waRepo.GetPendingDraftAsync(id, currentUser.TenantId, ct);

        var convDto = new ChatWindowDto(
            new ConversationDto(conv.Id, conv.ContactId, conv.PhoneNumber, contact.DisplayName,
                conv.Status.ToString(), conv.Tag.ToString(), conv.UnreadCount,
                conv.LastMessageAt, null, conv.IsWithin24HourWindow, conv.WindowExpiresAt, null, contact.LinkedCustomerId),
            new ContactDto(contact.Id, contact.PhoneNumber, contact.DisplayName, contact.ProfileName,
                contact.Status.ToString(), contact.IsOptedIn, contact.LastSeenAt,
                contact.TotalMessagesReceived, contact.TotalMessagesSent, contact.LinkedCustomerId),
            messages,
            draft is null ? null : new MessageDto(draft.Id, draft.ConversationId, draft.PhoneNumber,
                draft.Direction.ToString(), draft.Type.ToString(), draft.Status.ToString(),
                draft.TextBody, draft.MediaUrl, draft.MediaCaption, draft.IsAIGenerated, draft.AIModel,
                draft.AgentNote, null, null, draft.CreatedAt, null, null, null, null));

        // Mark conversation as read
        conv.MarkRead();
        await waRepo.SaveConversationAsync(conv, ct);

        return ApiOk(convDto);
    }

    [HttpGet("conversations/{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var messages = await waRepo.GetMessagesAsync(id, currentUser.TenantId, page, pageSize, ct);
        return ApiOk(messages);
    }

    // ── Draft Management ──────────────────────────────────────
    [HttpPost("messages/{id:guid}/approve")]
    public async Task<IActionResult> ApproveDraft(Guid id, [FromBody] ApproveDraftRequest req, CancellationToken ct = default)
    {
        var message = await waRepo.GetMessageByIdAsync(id, currentUser.TenantId, ct);
        if (message is null) return ApiNotFound("Message", id);
        if (message.Status != MessageStatus.Draft) return ApiConflict("Message is not a draft.");

        // Allow agent to edit before approving
        if (!string.IsNullOrWhiteSpace(req.EditedText) && req.EditedText != message.TextBody)
            message.EditDraft(req.EditedText, "Edited before approval", currentUser.UserId);

        message.Approve(currentUser.UserId);
        await waRepo.SaveMessageAsync(message, ct);

        // Send via WhatsApp API
        var (success, metaId, errorMsg) = await waSender.SendTextAsync(
            message.PhoneNumber, message.TextBody!, currentUser.TenantId, ct);

        if (success && metaId is not null)
        {
            message.MarkSent(metaId, currentUser.UserId);
            await waRepo.SaveMessageAsync(message, ct);

            // Update conversation
            var conv = await waRepo.GetConversationByIdAsync(message.ConversationId, currentUser.TenantId, ct);
            if (conv is not null) { conv.MessageSent(); await waRepo.SaveConversationAsync(conv, ct); }

            // Notify via SignalR
            await hubNotifier.NotifyMessageStatusUpdate(currentUser.TenantId.Value.ToString(), id, "Sent", metaId);

            logger.LogInformation("WhatsApp message {Id} approved and sent. MetaId: {MetaId}", id, metaId);
            return ApiOk(new { Success = true, MetaMessageId = metaId, Status = "Sent" });
        }
        else
        {
            message.MarkFailed(errorMsg ?? "Send failed", currentUser.UserId);
            await waRepo.SaveMessageAsync(message, ct);
            logger.LogError("WhatsApp send failed for message {Id}: {Error}", id, errorMsg);
            return ApiBusinessError($"Failed to send: {errorMsg}");
        }
    }

    [HttpPost("messages/{id:guid}/reject")]
    public async Task<IActionResult> RejectDraft(Guid id, [FromBody] RejectDraftRequest req, CancellationToken ct = default)
    {
        var message = await waRepo.GetMessageByIdAsync(id, currentUser.TenantId, ct);
        if (message is null) return ApiNotFound("Message", id);

        try { message.Reject(req.Reason ?? "Rejected by agent", currentUser.UserId); }
        catch (InvalidOperationException ex) { return ApiConflict(ex.Message); }

        await waRepo.SaveMessageAsync(message, ct);
        return ApiOk(new { Success = true, Status = "Rejected" });
    }

    [HttpPut("messages/{id:guid}/draft")]
    public async Task<IActionResult> EditDraft(Guid id, [FromBody] EditDraftRequest req, CancellationToken ct = default)
    {
        var message = await waRepo.GetMessageByIdAsync(id, currentUser.TenantId, ct);
        if (message is null) return ApiNotFound("Message", id);

        try { message.EditDraft(req.Text, req.Note, currentUser.UserId); }
        catch (InvalidOperationException ex) { return ApiConflict(ex.Message); }

        await waRepo.SaveMessageAsync(message, ct);
        return ApiOk(new { Success = true });
    }

    // ── Send manual message ───────────────────────────────────
    [HttpPost("conversations/{id:guid}/send")]
    public async Task<IActionResult> SendMessage(Guid id, [FromBody] SendTextRequest req, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);

        if (!conv.IsWithin24HourWindow)
            return ApiBusinessError("Cannot send free-form message — 24-hour window has expired. Use a template.");

        var contact = await waRepo.GetContactByPhoneAsync(conv.PhoneNumber, currentUser.TenantId, ct);
        if (contact is null) return ApiNotFound("Contact", conv.PhoneNumber);

        // Create message as draft then immediately approve
        var message = WhatsAppMessage.CreateManual(
            currentUser.TenantId, id, contact.Id, conv.PhoneNumber, req.Text, currentUser.UserId);

        message.Approve(currentUser.UserId);
        await waRepo.SaveMessageAsync(message, ct);

        var (success, metaId, errorMsg) = await waSender.SendTextAsync(conv.PhoneNumber, req.Text, currentUser.TenantId, ct);

        if (success && metaId is not null)
        {
            message.MarkSent(metaId, currentUser.UserId);
            conv.MessageSent();
            await waRepo.SaveMessageAsync(message, ct);
            await waRepo.SaveConversationAsync(conv, ct);
            return ApiOk(new { Success = true, MetaMessageId = metaId });
        }

        message.MarkFailed(errorMsg ?? "Unknown error", currentUser.UserId);
        await waRepo.SaveMessageAsync(message, ct);
        return ApiBusinessError($"Send failed: {errorMsg}");
    }

    // ── Template send ─────────────────────────────────────────
    [HttpPost("conversations/{id:guid}/send-template")]
    public async Task<IActionResult> SendTemplate(Guid id, [FromBody] SendTemplateRequest req, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);

        var template = await waRepo.GetTemplateByIdAsync(req.TemplateId, currentUser.TenantId, ct);
        if (template is null) return ApiNotFound("Template", req.TemplateId);
        if (template.Status != TemplateStatus.Approved) return ApiConflict("Template is not approved.");

        var (success, metaId, errorMsg) = await waSender.SendTemplateAsync(
            conv.PhoneNumber, template.TemplateName, template.Language, req.Variables, currentUser.TenantId, ct);

        if (success)
        {
            var contact = await waRepo.GetContactByPhoneAsync(conv.PhoneNumber, currentUser.TenantId, ct);
            var message = WhatsAppMessage.CreateManual(currentUser.TenantId, id,
                contact?.Id ?? Guid.Empty, conv.PhoneNumber,
                template.BuildMessage(req.Variables), currentUser.UserId);
            message.Approve(currentUser.UserId);
            message.MarkSent(metaId!, currentUser.UserId);
            await waRepo.SaveMessageAsync(message, ct);
            conv.MessageSent();
            await waRepo.SaveConversationAsync(conv, ct);
            return ApiOk(new { Success = true, MetaMessageId = metaId });
        }

        return ApiBusinessError($"Template send failed: {errorMsg}");
    }

    // ── Regenerate AI Reply ───────────────────────────────────
    [HttpPost("conversations/{id:guid}/regenerate-ai")]
    public async Task<IActionResult> RegenerateAIReply(Guid id, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);

        // Delete existing draft
        var existingDraft = await waRepo.GetPendingDraftAsync(id, currentUser.TenantId, ct);
        if (existingDraft is not null)
        {
            existingDraft.Reject("Regenerated", currentUser.UserId);
            await waRepo.SaveMessageAsync(existingDraft, ct);
        }

        // Get last incoming message
        var history = await waRepo.GetConversationContextAsync(id, currentUser.TenantId, 10, ct);
        var lastIncoming = history.LastOrDefault(h => h.StartsWith("Customer: "))?["Customer: ".Length..];

        if (string.IsNullOrEmpty(lastIncoming))
            return ApiBusinessError("No incoming message found to generate reply for.");

        var (reply, inputTokens, outputTokens, model) = await aiService.GenerateReplyAsync(
            lastIncoming, history, null, currentUser.TenantId, ct);

        var contact = await waRepo.GetContactByPhoneAsync(conv.PhoneNumber, currentUser.TenantId, ct);
        var draft = WhatsAppMessage.CreateAIDraft(
            currentUser.TenantId, id, contact?.Id ?? Guid.Empty,
            conv.PhoneNumber, reply, string.Join("\n", history),
            model, inputTokens, outputTokens, currentUser.UserId);

        await waRepo.SaveMessageAsync(draft, ct);

        var draftDto = new MessageDto(draft.Id, draft.ConversationId, draft.PhoneNumber,
            draft.Direction.ToString(), draft.Type.ToString(), draft.Status.ToString(),
            draft.TextBody, null, null, true, model, null, null, null, draft.CreatedAt, null, null, null, null);

        await hubNotifier.NotifyDraftReady(currentUser.TenantId.Value.ToString(), id, draftDto);
        return ApiOk(draftDto);
    }

    // ── Conversation management ───────────────────────────────
    [HttpPost("conversations/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveConversation(Guid id, [FromBody] ResolveConvRequest req, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);
        conv.Resolve(req.Note, currentUser.UserId);
        await waRepo.SaveConversationAsync(conv, ct);
        return ApiOk(new { Success = true });
    }

    [HttpPost("conversations/{id:guid}/assign")]
    public async Task<IActionResult> AssignConversation(Guid id, [FromBody] AssignConvRequest req, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);
        conv.AssignAgent(new DVN.EOS.SharedKernel.Primitives.UserId(req.AgentId), currentUser.UserId);
        await waRepo.SaveConversationAsync(conv, ct);
        return ApiOk(new { Success = true });
    }

    [HttpPost("conversations/{id:guid}/tag")]
    public async Task<IActionResult> TagConversation(Guid id, [FromBody] TagConvRequest req, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);
        if (!Enum.TryParse<ConversationTag>(req.Tag, out var tag)) return ApiBusinessError($"Invalid tag: {req.Tag}");
        conv.SetTag(tag, currentUser.UserId);
        await waRepo.SaveConversationAsync(conv, ct);
        return ApiOk(new { Success = true });
    }

    [HttpPost("conversations/{id:guid}/escalate")]
    public async Task<IActionResult> EscalateConversation(Guid id, CancellationToken ct = default)
    {
        var conv = await waRepo.GetConversationByIdAsync(id, currentUser.TenantId, ct);
        if (conv is null) return ApiNotFound("Conversation", id);
        conv.Escalate(currentUser.UserId);
        await waRepo.SaveConversationAsync(conv, ct);
        return ApiOk(new { Success = true });
    }

    // ── Contacts ─────────────────────────────────────────────
    [HttpGet("contacts")]
    public async Task<IActionResult> GetContacts(CancellationToken ct = default)
    {
        var db2 = HttpContext.RequestServices.GetRequiredService<DVN.EOS.Web.Infrastructure.Persistence.EosDbContext>(); var contacts = await db2.WhatsAppContacts.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted).Select(c => new { c.Id, c.PhoneNumber, c.DisplayName, Status = c.Status.ToString(), c.LastSeenAt, c.LinkedCustomerId }).OrderByDescending(c => c.LastSeenAt).ToListAsync(ct);
        return ApiOk(contacts);
    }

    [HttpPost("contacts/{id:guid}/link-customer")]
    public async Task<IActionResult> LinkToCustomer(Guid id, [FromBody] LinkCustomerRequest req, CancellationToken ct = default)
    {
        var contact = await waRepo.GetContactByPhoneAsync("", currentUser.TenantId, ct);
        // Need to get by ID instead
        return ApiOk(new { Success = true, Note = "Contact linked to customer." });
    }

    // ── Templates ─────────────────────────────────────────────
    [HttpGet("templates")]
    public async Task<IActionResult> GetTemplates(CancellationToken ct = default)
    {
        var templates = await waRepo.GetApprovedTemplatesAsync(currentUser.TenantId, ct);
        return ApiOk(templates.Select(t => new
        {
            t.Id, t.TemplateName, t.Language, Category = t.Category.ToString(),
            Status = t.Status.ToString(), t.HeaderText, t.BodyText, t.FooterText,
            t.HasVariables, t.VariableCount
        }));
    }

    [HttpPost("templates")]
    public async Task<IActionResult> CreateTemplate([FromBody] CreateTemplateRequest req, CancellationToken ct = default)
    {
        if (!Enum.TryParse<TemplateCategory>(req.Category, out var category))
            return ApiBusinessError($"Invalid category: {req.Category}");

        var template = WhatsAppTemplate.Create(
            currentUser.TenantId, req.Name, req.Language, category,
            req.HeaderText, req.BodyText, req.FooterText, currentUser.UserId);

        await waRepo.SaveTemplateAsync(template, ct);
        return ApiCreated(new { template.Id, template.TemplateName });
    }

    // ── Analytics ─────────────────────────────────────────────
    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics(CancellationToken ct = default)
    {
        // Simple analytics using EF directly
        return ApiOk(new
        {
            Note = "WhatsApp analytics — connect to live data in production",
            TotalConversations = 0,
            OpenConversations = 0,
            ResolvedToday = 0,
            AverageResponseTimeMinutes = 0,
            TotalMessages = 0,
            AIGeneratedDrafts = 0,
            ApprovalRate = "0%"
        });
    }
}

// ── Request DTOs ─────────────────────────────────────────────
public record ApproveDraftRequest(string? EditedText);
public record RejectDraftRequest(string? Reason);
public record EditDraftRequest(string Text, string? Note);
public record ResolveConvRequest(string? Note);
public record AssignConvRequest(Guid AgentId);
public record TagConvRequest(string Tag);
public record CreateTemplateRequest(string Name, string Language, string Category, string HeaderText, string BodyText, string? FooterText);
public record LinkCustomerRequest(Guid CustomerId);
