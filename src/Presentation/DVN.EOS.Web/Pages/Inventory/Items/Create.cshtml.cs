using DVN.EOS.Inventory.Domain;
using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory.Items;

[Authorize]
public class CreateModel(EosDbContext db, ICurrentUserService currentUser, ISequenceGenerator sequences) : PageModel
{
    [BindProperty] public string ItemType { get; set; } = "Consumable";
    [BindProperty] public string ItemName { get; set; } = "";
    [BindProperty] public string? SubCategory { get; set; }
    [BindProperty] public string? HSCode { get; set; }
    [BindProperty] public decimal ReorderPoint { get; set; } = 0;
    [BindProperty] public decimal ReorderQuantity { get; set; } = 0;
    [BindProperty] public Guid? PreferredVendorId { get; set; }

    // Finding / Consumable
    [BindProperty] public string Category { get; set; } = "";
    [BindProperty] public string UOM { get; set; } = "pcs";
    [BindProperty] public string TrackingType { get; set; } = "Quantity";

    // Metal
    [BindProperty] public string? MetalType { get; set; }
    [BindProperty] public decimal? Karat { get; set; }
    [BindProperty] public decimal? FinenessPpM { get; set; }

    // Stone
    [BindProperty] public int? StoneId { get; set; }
    [BindProperty] public int? ShapeId { get; set; }
    [BindProperty] public int? SizeId { get; set; }
    [BindProperty] public int? ColorId { get; set; }
    [BindProperty] public int? ClarityId { get; set; }
    [BindProperty] public string StoneCostUnit { get; set; } = "PerCarat";

    // ReadyPiece
    [BindProperty] public string? DesignIdText { get; set; }

    public List<Vendor> Vendors { get; private set; } = [];
    public List<MasterStone> Stones { get; private set; } = [];
    public List<MasterStoneShape> Shapes { get; private set; } = [];
    public List<MasterStoneSize> Sizes { get; private set; } = [];
    public List<MasterStoneColor> Colors { get; private set; } = [];
    public List<MasterStoneClarity> Clarities { get; private set; } = [];

    public async Task OnGetAsync() => await LoadDropdownsAsync();

    private async Task LoadDropdownsAsync()
    {
        Vendors = await db.Vendors
            .Where(v => v.Status != VendorStatus.Blacklisted && v.Status != VendorStatus.Inactive)
            .OrderBy(v => v.LegalName).ToListAsync();
        Stones = await db.MasterStones.Where(s => s.IsActive).OrderBy(s => s.StoneName).ToListAsync();
        Shapes = await db.MasterStoneShapes.Where(s => s.IsActive).OrderBy(s => s.ShapeName).ToListAsync();
        Sizes = await db.MasterStoneSizes.Where(s => s.IsActive).OrderBy(s => s.SizeName).ToListAsync();
        Colors = await db.MasterStoneColors.Where(s => s.IsActive).OrderBy(s => s.ColorName).ToListAsync();
        Clarities = await db.MasterStoneClarity.Where(s => s.IsActive).OrderBy(s => s.ClarityName).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(ItemName))
        {
            TempData["Error"] = "Item Name is required.";
            await LoadDropdownsAsync();
            return Page();
        }

        var tenantId = currentUser.TenantId;
        var by = currentUser.UserId;
        var code = await sequences.NextAsync(tenantId, "ITM");

        InventoryItem item;
        switch (ItemType)
        {
            case "RawMetal":
                if (string.IsNullOrWhiteSpace(MetalType) || Karat == null)
                {
                    TempData["Error"] = "Metal Type and Karat are required for Raw Metal items.";
                    await LoadDropdownsAsync();
                    return Page();
                }
                var fineness = FinenessPpM.HasValue && FinenessPpM.Value > 0
                    ? FinenessPpM.Value : ComputeFineness(Karat.Value);
                item = InventoryItem.CreateRawMetal(tenantId, code, ItemName.Trim(),
                    MetalType, Karat.Value, fineness, PreferredVendorId, by);
                break;

            case "RawStone":
                if (!StoneId.HasValue || !ShapeId.HasValue || !SizeId.HasValue
                    || !ColorId.HasValue || !ClarityId.HasValue)
                {
                    TempData["Error"] = "Stone, Shape, Size, Color and Clarity are required for Raw Stone items.";
                    await LoadDropdownsAsync();
                    return Page();
                }
                var costUnit = StoneCostUnit == "PerPiece"
                    ? InventoryCostUnit.PerPiece : InventoryCostUnit.PerCarat;
                item = InventoryItem.CreateRawStone(tenantId, code, ItemName.Trim(),
                    StoneId.Value, ShapeId.Value, SizeId.Value, ColorId.Value, ClarityId.Value,
                    costUnit, PreferredVendorId, by);
                break;

            case "ReadyPiece":
                Guid? designId = Guid.TryParse(DesignIdText, out var did) ? did : null;
                item = InventoryItem.CreateReadyPiece(tenantId, code, ItemName.Trim(),
                    designId, PreferredVendorId, by);
                break;

            default:
                if (string.IsNullOrWhiteSpace(Category))
                {
                    TempData["Error"] = "Category is required for Finding/Consumable items.";
                    await LoadDropdownsAsync();
                    return Page();
                }
                item = InventoryItem.Create(tenantId, code, ItemName.Trim(), Category, UOM, TrackingType, by);
                break;
        }

        item.SetCommonDetails(SubCategory?.Trim(), HSCode?.Trim(), ReorderPoint, ReorderQuantity, by);
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Item {code} — {ItemName} created.";
        return RedirectToPage("/Inventory/Items");
    }

    private static decimal ComputeFineness(decimal karat) => karat switch
    {
        24m => 999m,
        22m => 916m,
        18m => 750m,
        14m => 585m,
        _ => karat
    };
}
