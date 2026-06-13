using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.MES.Domain;

public class JobCard : Entity<Guid>
{
    private readonly List<JobCardEmployee> _employees = new();
    private readonly List<ProductionMedia> _media = new();

    public Guid ProductionOrderId { get; private set; }
    public TenantId TenantId { get; private set; } = default!;
    public Guid StageId { get; private set; }
    public string StageName { get; private set; } = default!;
    public int Sequence { get; private set; }
    public Guid? WorkstationId { get; private set; }
    public Guid? MachineId { get; private set; }
    public JobCardStatus Status { get; private set; }
    public DateTimeOffset? PlannedStart { get; private set; }
    public DateTimeOffset? PlannedEnd { get; private set; }
    public DateTimeOffset? ActualStart { get; private set; }
    public DateTimeOffset? ActualEnd { get; private set; }
    public int InputQuantity { get; private set; }
    public int OutputQuantity { get; private set; }
    public int ReworkQuantity { get; private set; }
    public int RejectQuantity { get; private set; }
    public decimal MetalIssuedGrams { get; private set; }
    public decimal MetalReturnedGrams { get; private set; }
    public int StandardTimeMinutes { get; private set; }
    public int? ActualTimeMinutes { get; private set; }
    public decimal? ProductivityRatio { get; private set; }
    public bool IsQCCheckpoint { get; private set; }
    public bool IsMandatory { get; private set; }
    public bool QCCheckpointPassed { get; private set; }
    public string? HoldReason { get; private set; }
    public string? Notes { get; private set; }
    public string? WorkerName { get; private set; }

    // Production tracking fields (captured on completion)
    public string? Department { get; private set; }
    public DateOnly? ReceivedDate { get; private set; }
    public int IssueQuantity { get; private set; }
    public decimal IssueWeightGrams { get; private set; }
    public int FindingQuantity { get; private set; }
    public decimal FindingWeightGrams { get; private set; }
    public int StoneQuantity { get; private set; }
    public decimal StoneWeightCarats { get; private set; }
    public decimal QCOkWeightGrams { get; private set; }
    public decimal QCRejectWeightGrams { get; private set; }
    public decimal ScrapWeightGrams { get; private set; }
    public decimal DustWeightGrams { get; private set; }
    public decimal LossWeightGrams { get; private set; }

    public IReadOnlyList<JobCardEmployee> Employees => _employees.AsReadOnly();
    public IReadOnlyList<ProductionMedia> Media => _media.AsReadOnly();

    private JobCard() { }

    internal static JobCard Create(
        Guid productionOrderId,
        TenantId tenantId,
        Guid stageId,
        string stageName,
        int sequence,
        int standardTimeMinutes,
        bool isQCCheckpoint,
        bool isMandatory) =>
        new()
        {
            Id = Guid.NewGuid(),
            ProductionOrderId = productionOrderId,
            TenantId = tenantId,
            StageId = stageId,
            StageName = stageName,
            Sequence = sequence,
            StandardTimeMinutes = standardTimeMinutes,
            IsQCCheckpoint = isQCCheckpoint,
            IsMandatory = isMandatory,
            Status = JobCardStatus.Pending
        };

    internal void Start(Guid workstationId, Guid? machineId, IEnumerable<Guid> employeeIds, UserId startedBy)
    {
        if (Status != JobCardStatus.Pending)
            throw new InvalidOperationException($"Job card cannot be started from '{Status}' status.");

        WorkstationId = workstationId;
        MachineId = machineId;
        Status = JobCardStatus.InProgress;
        ActualStart = DateTimeOffset.UtcNow;

        _employees.Clear();
        _employees.AddRange(employeeIds.Select((empId, i) =>
            new JobCardEmployee(Id, empId, i == 0, startedBy)));
    }

    internal void Complete(int outputQty, int rejectQty, int reworkQty, UserId completedBy)
    {
        if (Status != JobCardStatus.InProgress)
            throw new InvalidOperationException($"Job card cannot be completed from '{Status}' status.");

        if (IsQCCheckpoint && !QCCheckpointPassed)
            throw new InvalidOperationException(
                "This stage has a QC checkpoint that must pass before completion.");

        OutputQuantity = outputQty;
        RejectQuantity = rejectQty;
        ReworkQuantity = reworkQty;
        Status = JobCardStatus.Completed;
        ActualEnd = DateTimeOffset.UtcNow;

        if (ActualStart.HasValue)
        {
            ActualTimeMinutes = (int)(ActualEnd.Value - ActualStart.Value).TotalMinutes;
            ProductivityRatio = StandardTimeMinutes > 0 && ActualTimeMinutes > 0
                ? Math.Round((decimal)StandardTimeMinutes / ActualTimeMinutes.Value, 4) : null;
        }
    }

    public void SetWorkerComment(string? workerName, string? notes)
    {
        WorkerName = workerName?.Trim();
        Notes = notes?.Trim();
    }

    public void SetProductionDetails(
        string? department,
        DateOnly? receivedDate,
        int issueQuantity,
        decimal issueWeightGrams,
        int findingQuantity,
        decimal findingWeightGrams,
        int stoneQuantity,
        decimal stoneWeightCarats,
        decimal qcOkWeightGrams,
        decimal qcRejectWeightGrams,
        decimal scrapWeightGrams,
        decimal dustWeightGrams,
        decimal lossWeightGrams)
    {
        Department = department?.Trim();
        ReceivedDate = receivedDate;
        IssueQuantity = issueQuantity;
        IssueWeightGrams = issueWeightGrams;
        FindingQuantity = findingQuantity;
        FindingWeightGrams = findingWeightGrams;
        StoneQuantity = stoneQuantity;
        StoneWeightCarats = stoneWeightCarats;
        QCOkWeightGrams = qcOkWeightGrams;
        QCRejectWeightGrams = qcRejectWeightGrams;
        ScrapWeightGrams = scrapWeightGrams;
        DustWeightGrams = dustWeightGrams;
        LossWeightGrams = lossWeightGrams;
    }

    public void PassQCCheckpoint(UserId qcBy)
    {
        if (!IsQCCheckpoint) throw new InvalidOperationException("This stage is not a QC checkpoint.");
        QCCheckpointPassed = true;
    }

    public void PlaceOnHold(string reason)
    {
        if (Status != JobCardStatus.InProgress)
            throw new InvalidOperationException("Can only hold an in-progress job card.");
        HoldReason = reason;
        Status = JobCardStatus.OnHold;
    }

    public void ReleaseHold()
    {
        if (Status != JobCardStatus.OnHold)
            throw new InvalidOperationException("Job card is not on hold.");
        HoldReason = null;
        Status = JobCardStatus.InProgress;
    }

    public void RecordMetalIssue(decimal grams) => MetalIssuedGrams += grams;
    public void RecordMetalReturn(decimal grams) => MetalReturnedGrams += grams;

    public void AddMedia(string mediaType, string blobUri, string? thumbnailUri, long fileSizeBytes, UserId uploadedBy)
    {
        _media.Add(new ProductionMedia(Id, ProductionOrderId, TenantId, mediaType,
            StageName, blobUri, thumbnailUri, fileSizeBytes, uploadedBy));
    }
}

public enum JobCardStatus
{
    Pending, InProgress, QCCheckpoint, OnHold, Completed, Skipped, ReworkRequired
}

public class JobCardEmployee : Entity<Guid>
{
    public Guid JobCardId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public bool IsPrimary { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }
    public UserId AssignedBy { get; private set; } = default!;

    private JobCardEmployee() { }

    internal JobCardEmployee(Guid jobCardId, Guid employeeId, bool isPrimary, UserId assignedBy)
    {
        Id = Guid.NewGuid();
        JobCardId = jobCardId;
        EmployeeId = employeeId;
        IsPrimary = isPrimary;
        AssignedAt = DateTimeOffset.UtcNow;
        AssignedBy = assignedBy;
    }
}

public class ProductionMedia : Entity<Guid>
{
    public Guid JobCardId { get; private set; }
    public Guid ProductionOrderId { get; private set; }
    public TenantId TenantId { get; private set; } = default!;
    public string MediaType { get; private set; } = default!;
    public string StageName { get; private set; } = default!;
    public string BlobUri { get; private set; } = default!;
    public string? ThumbnailBlobUri { get; private set; }
    public long FileSizeBytes { get; private set; }
    public bool IsSharedWithCustomer { get; private set; }
    public UserId UploadedBy { get; private set; } = default!;
    public DateTimeOffset UploadedAt { get; private set; }

    private ProductionMedia() { }

    internal ProductionMedia(
        Guid jobCardId,
        Guid productionOrderId,
        TenantId tenantId,
        string mediaType,
        string stageName,
        string blobUri,
        string? thumbnailUri,
        long fileSizeBytes,
        UserId uploadedBy)
    {
        Id = Guid.NewGuid();
        JobCardId = jobCardId;
        ProductionOrderId = productionOrderId;
        TenantId = tenantId;
        MediaType = mediaType;
        StageName = stageName;
        BlobUri = blobUri;
        ThumbnailBlobUri = thumbnailUri;
        FileSizeBytes = fileSizeBytes;
        UploadedBy = uploadedBy;
        UploadedAt = DateTimeOffset.UtcNow;
    }

    public void ShareWithCustomer() => IsSharedWithCustomer = true;
    public void UnshareFromCustomer() => IsSharedWithCustomer = false;
}
