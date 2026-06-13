using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.PLM.Domain;

public class DesignMaster : AggregateRoot<Guid>
{
    private readonly List<DesignReference> _references = new();
    private readonly List<DesignStone> _stones = new();
    private readonly List<DesignMetal> _metals = new();
    private readonly List<DesignFinding> _findings = new();
    private readonly List<DesignImage> _images = new();
    private readonly List<DesignDimension> _dimensions = new();

    // Core identity
    public string SKUNumber { get; private set; } = default!;

    // Status: 1=Created, 2=Confirmed, 3=Rectification, 5=Active
    public int Status { get; private set; }

    // Category
    public int CategoryId { get; private set; }
    public string CategoryName { get; private set; } = default!;
    public int SubcategoryId { get; private set; }
    public string SubcategoryName { get; private set; } = default!;

    // Physical spec
    public decimal WaxWeight { get; private set; }
    public bool IsExclusiveClient { get; private set; }
    public string? ExclusiveClientName { get; private set; }
    public string? MasterDyeNumber { get; private set; }

    // Texture
    public int? MainTextureId { get; private set; }
    public string? MainTextureName { get; private set; }
    public int? SubTextureId { get; private set; }
    public string? SubTextureName { get; private set; }

    // Descriptive
    public string? Title { get; private set; }
    public string? Description { get; private set; }
    public string? Tags { get; private set; }

    // Navigations
    public IReadOnlyList<DesignReference> References => _references.AsReadOnly();
    public IReadOnlyList<DesignStone> Stones => _stones.AsReadOnly();
    public IReadOnlyList<DesignMetal> Metals => _metals.AsReadOnly();
    public IReadOnlyList<DesignFinding> Findings => _findings.AsReadOnly();
    public IReadOnlyList<DesignImage> Images => _images.AsReadOnly();
    public IReadOnlyList<DesignDimension> Dimensions => _dimensions.AsReadOnly();

    // Computed
    public bool IsActiveForQuotation => Status == 5;

    private DesignMaster() { }

    public static DesignMaster Create(
        Guid tenantId,
        string skuNumber,
        int categoryId,
        string categoryName,
        int subcategoryId,
        string subcategoryName,
        decimal waxWeight,
        bool isExclusiveClient,
        string? exclusiveClientName,
        string? masterDyeNumber,
        int? mainTextureId,
        string? mainTextureName,
        int? subTextureId,
        string? subTextureName,
        string? title,
        string? description,
        string? tags,
        Guid createdBy)
    {
        var design = new DesignMaster
        {
            Id = Guid.NewGuid(),
            TenantId = new TenantId(tenantId),
            SKUNumber = skuNumber,
            Status = 1, // Created
            CategoryId = categoryId,
            CategoryName = categoryName,
            SubcategoryId = subcategoryId,
            SubcategoryName = subcategoryName,
            WaxWeight = waxWeight,
            IsExclusiveClient = isExclusiveClient,
            ExclusiveClientName = exclusiveClientName,
            MasterDyeNumber = masterDyeNumber,
            MainTextureId = mainTextureId,
            MainTextureName = mainTextureName,
            SubTextureId = subTextureId,
            SubTextureName = subTextureName,
            Title = title,
            Description = description,
            Tags = tags,
        };
        design.SetCreated(new UserId(createdBy));
        return design;
    }

    public void Update(
        int categoryId,
        string categoryName,
        int subcategoryId,
        string subcategoryName,
        decimal waxWeight,
        bool isExclusiveClient,
        string? exclusiveClientName,
        string? masterDyeNumber,
        int? mainTextureId,
        string? mainTextureName,
        int? subTextureId,
        string? subTextureName,
        string? title,
        string? description,
        string? tags,
        Guid updatedBy)
    {
        CategoryId = categoryId;
        CategoryName = categoryName;
        SubcategoryId = subcategoryId;
        SubcategoryName = subcategoryName;
        WaxWeight = waxWeight;
        IsExclusiveClient = isExclusiveClient;
        ExclusiveClientName = exclusiveClientName;
        MasterDyeNumber = masterDyeNumber;
        MainTextureId = mainTextureId;
        MainTextureName = mainTextureName;
        SubTextureId = subTextureId;
        SubTextureName = subTextureName;
        Title = title;
        Description = description;
        Tags = tags;
        SetUpdated(new UserId(updatedBy));
    }

    public void Confirm(Guid updatedBy)
    {
        if (Status != 1)
            throw new InvalidOperationException($"Cannot confirm a design in status {Status}. Only Created (1) designs can be confirmed.");
        Status = 2;
        SetUpdated(new UserId(updatedBy));
    }

    public void Activate(Guid updatedBy)
    {
        if (Status != 2)
            throw new InvalidOperationException($"Cannot activate a design in status {Status}. Only Confirmed (2) designs can be activated.");
        Status = 5;
        SetUpdated(new UserId(updatedBy));
    }

    public void SetToRectification(Guid updatedBy)
    {
        if (Status is not (2 or 5))
            throw new InvalidOperationException($"Cannot send design to rectification from status {Status}.");
        Status = 3;
        SetUpdated(new UserId(updatedBy));
    }

    public void Reconfirm(Guid updatedBy)
    {
        if (Status != 3)
            throw new InvalidOperationException($"Cannot re-confirm a design in status {Status}. Only Rectification (3) designs can be re-confirmed.");
        Status = 2;
        SetUpdated(new UserId(updatedBy));
    }

    public void Deactivate(Guid updatedBy)
    {
        if (Status != 5)
            throw new InvalidOperationException($"Cannot deactivate a design in status {Status}. Only Active (5) designs can be deactivated.");
        Status = 2;
        SetUpdated(new UserId(updatedBy));
    }

    public DesignStone AddStone(
        int stoneId, string stoneName,
        int shapeId, string shapeName,
        int sizeId, string sizeName,
        int colorId, string colorName,
        int clarityId, string clarityName,
        decimal quantity, bool isDefault, int sequence)
    {
        var stone = DesignStone.Create(
            Id, stoneId, stoneName, shapeId, shapeName,
            sizeId, sizeName, colorId, colorName,
            clarityId, clarityName, quantity, isDefault, sequence);
        _stones.Add(stone);
        return stone;
    }

    public void RemoveStone(Guid stoneId)
    {
        var stone = _stones.FirstOrDefault(s => s.Id == stoneId);
        if (stone is not null) _stones.Remove(stone);
    }

    public DesignMetal AddMetal(
        int metalId, string metalName,
        int karatId, string karatName,
        int toneId, string toneName,
        bool isDefault, int sequence)
    {
        var metal = DesignMetal.Create(
            Id, metalId, metalName, karatId, karatName,
            toneId, toneName, isDefault, sequence);
        _metals.Add(metal);
        return metal;
    }

    public void RemoveMetal(Guid metalId)
    {
        var metal = _metals.FirstOrDefault(m => m.Id == metalId);
        if (metal is not null) _metals.Remove(metal);
    }

    public DesignFinding AddFinding(
        string findingType, string? description,
        decimal quantity, string uom, int sequence)
    {
        var finding = DesignFinding.Create(Id, findingType, description, quantity, uom, sequence);
        _findings.Add(finding);
        return finding;
    }

    public void RemoveFinding(Guid findingId)
    {
        var finding = _findings.FirstOrDefault(f => f.Id == findingId);
        if (finding is not null) _findings.Remove(finding);
    }

    public DesignImage AddImage(
        DesignMediaType mediaType, string fileName,
        string? blobUrl, bool isMain, int sequence, Guid uploadedBy)
    {
        if (isMain)
        {
            foreach (var img in _images.Where(i => i.IsMain))
                img.UnsetMain();
        }
        var image = DesignImage.Create(Id, mediaType, fileName, blobUrl, isMain, sequence, uploadedBy);
        _images.Add(image);
        return image;
    }

    public void SetDimension(
        DesignDimensionType dimensionType,
        string? size,
        decimal? width, decimal? height, decimal? thickness,
        decimal? length, decimal? innerDiameter, decimal? outerDiameter)
    {
        var existing = _dimensions.FirstOrDefault(d => d.DimensionType == dimensionType);
        if (existing is not null)
        {
            existing.Update(dimensionType, size, width, height, thickness, length, innerDiameter, outerDiameter);
        }
        else
        {
            var dim = DesignDimension.Create(Id, dimensionType, size, width, height, thickness, length, innerDiameter, outerDiameter);
            _dimensions.Add(dim);
        }
    }

    public static string GetStatusLabel(int status) => status switch
    {
        1 => "Created",
        2 => "Confirmed",
        3 => "Rectification",
        5 => "Active",
        _ => "Unknown"
    };
}
