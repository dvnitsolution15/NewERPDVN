using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Quality.Domain;

public enum InspectionType { IQC, InProcess, Final }
public enum InspectionResult { Pass, Fail, ConditionalPass }
public enum DefectSeverity { Critical, Major, Minor }

public class QualityInspection : AggregateRoot<Guid>
{
    private readonly List<InspectionCriterion> _criteria = new();
    private readonly List<DefectFound> _defects = new();

    public InspectionType InspectionType { get; private set; }
    public Guid? GRNId { get; private set; }
    public Guid? JobCardId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public UserId InspectorId { get; private set; } = default!;
    public DateOnly InspectionDate { get; private set; }
    public int TotalPiecesInspected { get; private set; }
    public int? SampleSize { get; private set; }
    public string? AQLLevel { get; private set; }
    public InspectionResult? OverallResult { get; private set; }
    public UserId? AuthorizingOfficerId { get; private set; }
    public string? ConditionalPassReason { get; private set; }
    public Guid? CertificateDocumentId { get; private set; }

    public IReadOnlyList<InspectionCriterion> Criteria => _criteria.AsReadOnly();
    public IReadOnlyList<DefectFound> Defects => _defects.AsReadOnly();

    private QualityInspection() { }

    public static QualityInspection Create(
        TenantId tenantId,
        InspectionType inspectionType,
        Guid? grnId,
        Guid? jobCardId,
        Guid? productionOrderId,
        UserId inspectorId,
        int totalPieces,
        int? sampleSize,
        string? aqlLevel,
        UserId createdBy)
    {
        var inspection = new QualityInspection
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InspectionType = inspectionType,
            GRNId = grnId,
            JobCardId = jobCardId,
            ProductionOrderId = productionOrderId,
            InspectorId = inspectorId,
            InspectionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            TotalPiecesInspected = totalPieces,
            SampleSize = sampleSize,
            AQLLevel = aqlLevel
        };
        inspection.SetCreated(createdBy);
        return inspection;
    }

    public void AddCriterion(string name, string type, string? expected, string? actual, string result, string? notes)
    {
        _criteria.Add(new InspectionCriterion(Id, name, type, expected, actual, result, notes));
    }

    public void RecordDefect(Guid defectId, int count, string? notes)
    {
        var existing = _defects.FirstOrDefault(d => d.DefectId == defectId);
        if (existing is not null) existing.AddCount(count);
        else _defects.Add(new DefectFound(Id, defectId, count, notes));
    }

    public void RecordResult(InspectionResult result, UserId recordedBy, UserId? authorizingOfficer = null, string? conditionalReason = null)
    {
        OverallResult = result;
        if (result == InspectionResult.ConditionalPass)
        {
            AuthorizingOfficerId = authorizingOfficer ?? throw new ArgumentException("Authorizing officer required for conditional pass.");
            ConditionalPassReason = conditionalReason;
        }
        SetUpdated(recordedBy);
    }

    public void AttachCertificate(Guid documentId, UserId updatedBy)
    {
        if (OverallResult != InspectionResult.Pass)
            throw new InvalidOperationException("Certificate can only be issued for passed inspections.");
        CertificateDocumentId = documentId;
        SetUpdated(updatedBy);
    }
}

public class InspectionCriterion : Entity<Guid>
{
    public Guid InspectionId { get; private set; }
    public string CriterionName { get; private set; } = default!;
    public string CriterionType { get; private set; } = default!;
    public string? ExpectedValue { get; private set; }
    public string? ActualValue { get; private set; }
    public string Result { get; private set; } = default!;
    public string? Notes { get; private set; }

    private InspectionCriterion() { }
    internal InspectionCriterion(Guid inspId, string name, string type, string? expected, string? actual, string result, string? notes)
    {
        Id = Guid.NewGuid(); InspectionId = inspId; CriterionName = name; CriterionType = type;
        ExpectedValue = expected; ActualValue = actual; Result = result; Notes = notes;
    }
}

public class DefectFound : Entity<Guid>
{
    public Guid InspectionId { get; private set; }
    public Guid DefectId { get; private set; }
    public int DefectCount { get; private set; }
    public string? Notes { get; private set; }

    private DefectFound() { }
    internal DefectFound(Guid inspId, Guid defectId, int count, string? notes)
    {
        Id = Guid.NewGuid(); InspectionId = inspId; DefectId = defectId; DefectCount = count; Notes = notes;
    }
    internal void AddCount(int count) => DefectCount += count;
}

public class DefectMaster : AggregateRoot<Guid>
{
    public string DefectCode { get; private set; } = default!;
    public string DefectName { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public DefectSeverity Severity { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    private DefectMaster() { }

    public static DefectMaster Create(TenantId tenantId, string code, string name, string category, DefectSeverity severity, UserId createdBy)
    {
        var d = new DefectMaster { Id = Guid.NewGuid(), TenantId = tenantId, DefectCode = code, DefectName = name, Category = category, Severity = severity, IsActive = true };
        d.SetCreated(createdBy);
        return d;
    }
}

public class CAPA : AggregateRoot<Guid>
{
    public string CAPANumber { get; private set; } = default!;
    public Guid? TriggerDefectId { get; private set; }
    public string DefectType { get; private set; } = default!;
    public string? OriginStage { get; private set; }
    public decimal? TriggerRate { get; private set; }
    public string? RootCauseAnalysis { get; private set; }
    public string? CorrectiveAction { get; private set; }
    public string? PreventiveAction { get; private set; }
    public UserId OwnerId { get; private set; } = default!;
    public DateOnly TargetDate { get; private set; }
    public CAPAStatus Status { get; private set; }
    public string? ClosureEvidence { get; private set; }
    public UserId? ClosedBy { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    private CAPA() { }

    public static CAPA Create(TenantId tenantId, string capaNumber, string defectType, UserId ownerId, DateOnly targetDate, UserId createdBy)
    {
        var c = new CAPA { Id = Guid.NewGuid(), TenantId = tenantId, CAPANumber = capaNumber, DefectType = defectType, OwnerId = ownerId, TargetDate = targetDate, Status = CAPAStatus.Open };
        c.SetCreated(createdBy);
        return c;
    }

    public void Close(string evidence, UserId closedBy)
    {
        Status = CAPAStatus.Closed;
        ClosureEvidence = evidence;
        ClosedBy = closedBy;
        ClosedAt = DateTimeOffset.UtcNow;
        SetUpdated(closedBy);
    }
}

public enum CAPAStatus { Open, UnderInvestigation, RootCauseIdentified, ActionsDefined, ImplementationInProgress, PendingVerification, Closed, Overdue }
