using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.WhatsApp.Domain;

public enum TemplateCategory { Marketing, Utility, Authentication }
public enum TemplateStatus { Draft, Submitted, Approved, Rejected }

public class WhatsAppTemplate : AggregateRoot<Guid>
{
    public string TemplateName { get; private set; } = default!;
    public string Language { get; private set; } = "en";
    public TemplateCategory Category { get; private set; }
    public TemplateStatus Status { get; private set; }
    public string HeaderText { get; private set; } = default!;
    public string BodyText { get; private set; } = default!;
    public string? FooterText { get; private set; }
    public string? MetaTemplateId { get; private set; }
    public bool HasVariables { get; private set; }
    public int VariableCount { get; private set; }
    public string? SampleValues { get; private set; }  // JSON

    private WhatsAppTemplate() { }

    public static WhatsAppTemplate Create(
        TenantId tenantId,
        string name,
        string language,
        TemplateCategory category,
        string headerText,
        string bodyText,
        string? footerText,
        UserId createdBy)
    {
        var variableCount = CountVariables(bodyText) + CountVariables(headerText);
        var template = new WhatsAppTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TemplateName = name.Trim().ToLowerInvariant().Replace(" ", "_"),
            Language = language,
            Category = category,
            HeaderText = headerText,
            BodyText = bodyText,
            FooterText = footerText,
            Status = TemplateStatus.Draft,
            HasVariables = variableCount > 0,
            VariableCount = variableCount
        };
        template.SetCreated(createdBy);
        return template;
    }

    private static int CountVariables(string text)
    {
        int count = 0;
        int idx = 0;
        while ((idx = text.IndexOf("{{", idx)) >= 0)
        {
            count++;
            idx += 2;
        }
        return count;
    }

    public void MarkApproved(string metaTemplateId, UserId updatedBy)
    {
        MetaTemplateId = metaTemplateId;
        Status = TemplateStatus.Approved;
        SetUpdated(updatedBy);
    }

    public string BuildMessage(IEnumerable<string> variableValues)
    {
        var body = BodyText;
        int i = 1;
        foreach (var val in variableValues)
            body = body.Replace($"{{{{{i++}}}}}", val);
        return body;
    }
}
