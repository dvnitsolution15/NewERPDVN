using DVN.EOS.WhatsApp.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class WhatsAppContactConfiguration : IEntityTypeConfiguration<WhatsAppContact>
{
    public void Configure(EntityTypeBuilder<WhatsAppContact> b)
    {
        b.ToTable("Contacts", "whatsapp");
        b.HasKey(x => x.Id);
        b.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(200);
        b.Property(x => x.ProfileName).HasMaxLength(200);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.PhoneNumber }).IsUnique().HasFilter("[IsDeleted]=0");
        b.Ignore(x => x.DomainEvents);
    }
}

public class WhatsAppConversationConfiguration : IEntityTypeConfiguration<WhatsAppConversation>
{
    public void Configure(EntityTypeBuilder<WhatsAppConversation> b)
    {
        b.ToTable("Conversations", "whatsapp");
        b.HasKey(x => x.Id);
        b.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Tag).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Subject).HasMaxLength(300);
        b.Property(x => x.ResolutionNote).HasMaxLength(1000);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.Status, x.LastMessageAt });
        b.HasIndex(x => new { x.TenantId, x.ContactId });
        b.Ignore(x => x.DomainEvents);
    }
}

public class WhatsAppMessageConfiguration : IEntityTypeConfiguration<WhatsAppMessage>
{
    public void Configure(EntityTypeBuilder<WhatsAppMessage> b)
    {
        b.ToTable("Messages", "whatsapp");
        b.HasKey(x => x.Id);
        b.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.Direction).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.TextBody).HasColumnType("nvarchar(max)");
        b.Property(x => x.MediaUrl).HasMaxLength(2000);
        b.Property(x => x.MediaMimeType).HasMaxLength(100);
        b.Property(x => x.MediaCaption).HasMaxLength(1000);
        b.Property(x => x.MetaMessageId).HasMaxLength(200);
        b.Property(x => x.AIPromptTokens).HasColumnType("nvarchar(max)");
        b.Property(x => x.AIResponse).HasColumnType("nvarchar(max)");
        b.Property(x => x.AIModel).HasMaxLength(100);
        b.Property(x => x.AgentNote).HasMaxLength(500);
        b.Property(x => x.ErrorMessage).HasMaxLength(1000);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        // Use PAGE compression for large message volumes
        b.HasIndex(x => new { x.TenantId, x.ConversationId, x.CreatedAt });
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.HasIndex(x => x.MetaMessageId);
        b.Ignore(x => x.DomainEvents);
    }
}

public class WhatsAppTemplateConfiguration : IEntityTypeConfiguration<WhatsAppTemplate>
{
    public void Configure(EntityTypeBuilder<WhatsAppTemplate> b)
    {
        b.ToTable("Templates", "whatsapp");
        b.HasKey(x => x.Id);
        b.Property(x => x.TemplateName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Language).HasMaxLength(10).HasDefaultValue("en");
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.HeaderText).HasMaxLength(500);
        b.Property(x => x.BodyText).HasMaxLength(4096).IsRequired();
        b.Property(x => x.FooterText).HasMaxLength(500);
        b.Property(x => x.MetaTemplateId).HasMaxLength(200);
        b.Property(x => x.SampleValues).HasColumnType("nvarchar(max)");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.TemplateName }).IsUnique().HasFilter("[IsDeleted]=0");
        b.Ignore(x => x.DomainEvents);
    }
}
