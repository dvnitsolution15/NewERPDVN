using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.WhatsApp.Application.DTOs;
using DVN.EOS.WhatsApp.Application.Services;
using DVN.EOS.WhatsApp.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services;

public class WhatsAppRepository(EosDbContext db) : IWhatsAppRepository
{
    // ── Conversations ─────────────────────────────────────────
    public async Task<WhatsAppConversation?> GetConversationByPhoneAsync(string phone, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.PhoneNumber == phone && c.TenantId == tenantId && !c.IsDeleted &&
                                      c.Status != ConversationStatus.Resolved, ct)
        ?? await db.WhatsAppConversations
            .OrderByDescending(c => c.LastMessageAt)
            .FirstOrDefaultAsync(c => c.PhoneNumber == phone && c.TenantId == tenantId && !c.IsDeleted, ct);

    public async Task<WhatsAppConversation?> GetConversationByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppConversations.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && !c.IsDeleted, ct);

    public async Task<List<ConversationDto>> GetConversationsAsync(
        TenantId tenantId, string? status, string? tag, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.WhatsAppConversations
            .Where(c => c.TenantId == tenantId && !c.IsDeleted);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ConversationStatus>(status, out var s))
            q = q.Where(c => c.Status == s);
        if (!string.IsNullOrWhiteSpace(tag) && Enum.TryParse<ConversationTag>(tag, out var t))
            q = q.Where(c => c.Tag == t);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.PhoneNumber.Contains(search));

        var conversations = await q
            .OrderByDescending(c => c.UnreadCount > 0)
            .ThenByDescending(c => c.LastMessageAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        var results = new List<ConversationDto>();
        foreach (var conv in conversations)
        {
            var contact = await db.WhatsAppContacts
                .FirstOrDefaultAsync(c => c.Id == conv.ContactId && c.TenantId == tenantId, ct);

            var lastMsg = await db.WhatsAppMessages
                .Where(m => m.ConversationId == conv.Id && !m.IsDeleted)
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new { m.TextBody, m.Type })
                .FirstOrDefaultAsync(ct);

            results.Add(new ConversationDto(
                conv.Id, conv.ContactId, conv.PhoneNumber,
                contact?.DisplayName,
                conv.Status.ToString(), conv.Tag.ToString(),
                conv.UnreadCount, conv.LastMessageAt,
                lastMsg?.TextBody?.Length > 60
                    ? lastMsg.TextBody[..60] + "…"
                    : lastMsg?.TextBody ?? $"[{lastMsg?.Type}]",
                conv.IsWithin24HourWindow, conv.WindowExpiresAt,
                null, contact?.LinkedCustomerId));
        }

        return results;
    }

    public async Task SaveConversationAsync(WhatsAppConversation conversation, CancellationToken ct = default)
    {
        var entry = db.Entry(conversation);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.WhatsAppConversations.Add(conversation);
        await db.SaveChangesAsync(ct);
        conversation.ClearDomainEvents();
    }

    // ── Contacts ─────────────────────────────────────────────
    public async Task<WhatsAppContact?> GetContactByPhoneAsync(string phone, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppContacts.FirstOrDefaultAsync(c => c.PhoneNumber == phone && c.TenantId == tenantId && !c.IsDeleted, ct);

    public async Task<WhatsAppContact> GetOrCreateContactAsync(string phone, string? profileName, TenantId tenantId, UserId systemUserId, CancellationToken ct = default)
    {
        var existing = await GetContactByPhoneAsync(phone, tenantId, ct);
        if (existing is not null)
        {
            if (!string.IsNullOrEmpty(profileName) && existing.ProfileName != profileName)
                existing.UpdateProfile(profileName, profileName, systemUserId);
            existing.UpdateLastSeen();
            await db.SaveChangesAsync(ct);
            return existing;
        }

        var contact = WhatsAppContact.Create(tenantId, phone, profileName, systemUserId);
        db.WhatsAppContacts.Add(contact);
        await db.SaveChangesAsync(ct);
        return contact;
    }

    public async Task SaveContactAsync(WhatsAppContact contact, CancellationToken ct = default)
    {
        var entry = db.Entry(contact);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.WhatsAppContacts.Add(contact);
        await db.SaveChangesAsync(ct);
        contact.ClearDomainEvents();
    }

    // ── Messages ─────────────────────────────────────────────
    public async Task<List<MessageDto>> GetMessagesAsync(Guid conversationId, TenantId tenantId, int page, int pageSize, CancellationToken ct = default)
    {
        var msgs = await db.WhatsAppMessages
            .Where(m => m.ConversationId == conversationId && m.TenantId == tenantId && !m.IsDeleted)
            .OrderBy(m => m.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return msgs.Select(m => new MessageDto(
            m.Id, m.ConversationId, m.PhoneNumber,
            m.Direction.ToString(), m.Type.ToString(), m.Status.ToString(),
            m.TextBody, m.MediaUrl, m.MediaCaption,
            m.IsAIGenerated, m.AIModel, m.AgentNote,
            m.MetaMessageId, m.ErrorMessage, m.CreatedAt,
            m.DeliveredAt, m.ReadAt,
            m.SentByAgentId?.Value.ToString(), m.ApprovedByAgentId?.Value.ToString()
        )).ToList();
    }

    public async Task<WhatsAppMessage?> GetMessageByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppMessages.FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId && !m.IsDeleted, ct);

    public async Task<WhatsAppMessage?> GetMessageByMetaIdAsync(string metaId, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppMessages.FirstOrDefaultAsync(m => m.MetaMessageId == metaId && m.TenantId == tenantId, ct);

    public async Task<WhatsAppMessage?> GetPendingDraftAsync(Guid conversationId, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppMessages
            .Where(m => m.ConversationId == conversationId && m.TenantId == tenantId &&
                       m.Status == MessageStatus.Draft && m.Direction == MessageDirection.Outgoing && !m.IsDeleted)
            .OrderByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task SaveMessageAsync(WhatsAppMessage message, CancellationToken ct = default)
    {
        var entry = db.Entry(message);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.WhatsAppMessages.Add(message);
        await db.SaveChangesAsync(ct);
        message.ClearDomainEvents();
    }

    // ── Templates ─────────────────────────────────────────────
    public async Task<List<WhatsAppTemplate>> GetApprovedTemplatesAsync(TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppTemplates
            .Where(t => t.TenantId == tenantId && t.Status == TemplateStatus.Approved && !t.IsDeleted)
            .ToListAsync(ct);

    public async Task<WhatsAppTemplate?> GetTemplateByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.WhatsAppTemplates.FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted, ct);

    public async Task SaveTemplateAsync(WhatsAppTemplate template, CancellationToken ct = default)
    {
        var entry = db.Entry(template);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.WhatsAppTemplates.Add(template);
        await db.SaveChangesAsync(ct);
        template.ClearDomainEvents();
    }

    // ── AI Context ────────────────────────────────────────────
    public async Task<List<string>> GetConversationContextAsync(Guid conversationId, TenantId tenantId, int lastN = 10, CancellationToken ct = default)
    {
        var messages = await db.WhatsAppMessages
            .Where(m => m.ConversationId == conversationId && m.TenantId == tenantId &&
                       !m.IsDeleted && m.TextBody != null &&
                       m.Status != MessageStatus.Draft && m.Status != MessageStatus.Failed)
            .OrderByDescending(m => m.CreatedAt)
            .Take(lastN)
            .Select(m => new { m.Direction, m.TextBody, m.CreatedAt })
            .ToListAsync(ct);

        return messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => $"{(m.Direction == MessageDirection.Incoming ? "Customer" : "Agent")}: {m.TextBody}")
            .ToList();
    }
}
