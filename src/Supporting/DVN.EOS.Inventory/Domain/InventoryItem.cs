using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Inventory.Domain;

public enum InventoryItemType { RawMetal, RawStone, ReadyPiece, Finding, Consumable }
public enum InventoryBaseUnit { Gram, Carat, Piece }
public enum InventoryCostUnit { PerGram, PerCarat, PerPiece }

public class InventoryItem : AggregateRoot<Guid>
{
    public string ItemCode { get; private set; } = default!;
    public string ItemName { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public string? SubCategory { get; private set; }
    public string UOM { get; private set; } = default!;
    public string TrackingType { get; private set; } = "Quantity";
    public string? MetalType { get; private set; }
    public decimal? Karat { get; private set; }
    public string? HSCode { get; private set; }
    public decimal ReorderPoint { get; private set; }
    public decimal ReorderQuantity { get; private set; }
    public Guid? PreferredVendorId { get; private set; }
    public string? BarcodeValue { get; private set; }
    public string? QRCodeValue { get; private set; }
    public bool IsActive { get; private set; }

    // ── Jewelry-grade extensions (Phase 1) ───────────────────
    public InventoryItemType ItemType { get; private set; } = InventoryItemType.Consumable;
    /// <summary>Per-mille fineness: 18K=750, 22K=916, 925=Silver. Required for RawMetal items.</summary>
    public decimal? FinenessPpM { get; private set; }
    public InventoryBaseUnit BaseUnit { get; private set; } = InventoryBaseUnit.Piece;
    public InventoryCostUnit CostUnit { get; private set; } = InventoryCostUnit.PerPiece;
    // Stone attributes (populated for RawStone items)
    public int? StoneId { get; private set; }
    public int? ShapeId { get; private set; }
    public int? SizeId { get; private set; }
    public int? ColorId { get; private set; }
    public int? ClarityId { get; private set; }
    // ReadyPiece link
    public Guid? DesignId { get; private set; }
    // Concurrency token
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private InventoryItem() { }

    public static InventoryItem Create(TenantId tenantId, string code, string name, string category,
        string uom, string trackingType, UserId createdBy)
    {
        var item = new InventoryItem
        {
            Id = Guid.NewGuid(), TenantId = tenantId, ItemCode = code, ItemName = name,
            Category = category, UOM = uom, TrackingType = trackingType, IsActive = true
        };
        item.SetCreated(createdBy);
        return item;
    }

    public static InventoryItem CreateRawMetal(TenantId tenantId, string code, string name,
        string metalType, decimal karat, decimal finenessPpM, Guid? preferredVendorId, UserId createdBy)
    {
        var item = Create(tenantId, code, name, "Raw Metal", "g", "Weight", createdBy);
        item.ItemType = InventoryItemType.RawMetal;
        item.MetalType = metalType;
        item.Karat = karat;
        item.FinenessPpM = finenessPpM;
        item.BaseUnit = InventoryBaseUnit.Gram;
        item.CostUnit = InventoryCostUnit.PerGram;
        item.PreferredVendorId = preferredVendorId;
        item.UOM = "g";
        return item;
    }

    public static InventoryItem CreateRawStone(TenantId tenantId, string code, string name,
        int stoneId, int shapeId, int sizeId, int colorId, int clarityId,
        InventoryCostUnit costUnit, Guid? preferredVendorId, UserId createdBy)
    {
        var item = Create(tenantId, code, name, "Raw Stone", "cts", "Weight", createdBy);
        item.ItemType = InventoryItemType.RawStone;
        item.StoneId = stoneId;
        item.ShapeId = shapeId;
        item.SizeId = sizeId;
        item.ColorId = colorId;
        item.ClarityId = clarityId;
        item.BaseUnit = InventoryBaseUnit.Carat;
        item.CostUnit = costUnit;
        item.PreferredVendorId = preferredVendorId;
        return item;
    }

    public static InventoryItem CreateReadyPiece(TenantId tenantId, string code, string name,
        Guid? designId, Guid? preferredVendorId, UserId createdBy)
    {
        var item = Create(tenantId, code, name, "Ready Piece", "pcs", "Quantity", createdBy);
        item.ItemType = InventoryItemType.ReadyPiece;
        item.DesignId = designId;
        item.BaseUnit = InventoryBaseUnit.Piece;
        item.CostUnit = InventoryCostUnit.PerPiece;
        item.PreferredVendorId = preferredVendorId;
        return item;
    }

    public void SetCommonDetails(string? subCategory, string? hsCode, decimal reorderPoint, decimal reorderQty, UserId by)
    {
        SubCategory = subCategory;
        HSCode = hsCode;
        ReorderPoint = reorderPoint;
        ReorderQuantity = reorderQty;
        SetUpdated(by);
    }

    public void AssignBarcode(string barcode, string qrCode, UserId updatedBy)
    {
        BarcodeValue = barcode; QRCodeValue = qrCode; SetUpdated(updatedBy);
    }

    public void Deactivate(UserId deactivatedBy) { IsActive = false; SetUpdated(deactivatedBy); }

    public void SetFineness(decimal finenessPpM, UserId updatedBy)
    {
        if (ItemType != InventoryItemType.RawMetal)
            throw new InvalidOperationException("Fineness can only be set on RawMetal items.");
        FinenessPpM = finenessPpM;
        SetUpdated(updatedBy);
    }
}
