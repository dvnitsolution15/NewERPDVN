using DVN.EOS.PLM.Application;
using DVN.EOS.PLM.Application.DTOs;
using DVN.EOS.PLM.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class DesignMasterRepository(EosDbContext db) : IDesignMasterRepository
{
    // ── Read ─────────────────────────────────────────────────────
    public async Task<DesignMaster?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken ct = default) =>
        await db.DesignMasters
            .Include(d => d.References)
            .Include(d => d.Stones)
            .Include(d => d.Metals)
            .Include(d => d.Findings)
            .Include(d => d.Images)
            .Include(d => d.Dimensions)
            .FirstOrDefaultAsync(d => d.Id == id
                && d.TenantId == new TenantId(tenantId)
                && !d.IsDeleted, ct);

    public async Task<DesignMaster?> GetBySKUAsync(string sku, Guid tenantId, CancellationToken ct = default) =>
        await db.DesignMasters
            .Include(d => d.References)
            .Include(d => d.Stones)
            .Include(d => d.Metals)
            .Include(d => d.Findings)
            .Include(d => d.Images)
            .Include(d => d.Dimensions)
            .FirstOrDefaultAsync(d => d.SKUNumber == sku
                && d.TenantId == new TenantId(tenantId)
                && !d.IsDeleted, ct);

    public async Task<(List<DesignListDto> Items, int Total)> GetPagedAsync(
        Guid tenantId, int page, int pageSize,
        string? search, int? categoryId, int? status,
        CancellationToken ct = default)
    {
        var tid = new TenantId(tenantId);
        var q = db.DesignMasters.Where(d => d.TenantId == tid && !d.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(d => d.SKUNumber.Contains(search)
                           || (d.Title != null && d.Title.Contains(search)));
        if (categoryId.HasValue)
            q = q.Where(d => d.CategoryId == categoryId.Value);
        if (status.HasValue)
            q = q.Where(d => d.Status == status.Value);

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(d => d.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DesignListDto(
                d.Id, d.SKUNumber, d.CategoryName, d.SubcategoryName,
                d.WaxWeight, d.Status, StatusLabel(d.Status),
                d.MainTextureName, d.Title, d.Status == 5))
            .ToListAsync(ct);

        return (items, total);
    }

    // ── Design-level save ────────────────────────────────────────
    public async Task SaveAsync(DesignMaster design, CancellationToken ct = default)
    {
        if (db.Entry(design).State == EntityState.Detached)
            db.DesignMasters.Add(design);
        await db.SaveChangesAsync(ct);
        design.ClearDomainEvents();
    }

    // ── SKU code dictionaries ─────────────────────────────────────────
    private static readonly Dictionary<string, string> _catCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Rings"] = "RNG", ["Ring"] = "RNG",
        ["Earrings"] = "EAR", ["Earring"] = "EAR",
        ["Necklaces"] = "NCK", ["Necklace"] = "NCK",
        ["Bracelets"] = "BRC", ["Bracelet"] = "BRC",
        ["Bangles"] = "BGL", ["Bangle"] = "BGL",
        ["Pendants"] = "PND", ["Pendant"] = "PND",
        ["Chains"] = "CHN", ["Chain"] = "CHN",
        ["Anklets"] = "ANK", ["Anklet"] = "ANK",
        ["Cufflinks"] = "CFL", ["Cufflink"] = "CFL",
        ["Sets"] = "SET", ["Set"] = "SET",
        ["Findings"] = "FND", ["Finding"] = "FND",
        ["Spacers"] = "SPC", ["Spacer"] = "SPC",
        ["Rosaries"] = "RSR", ["Rosary"] = "RSR",
        ["Tanmania"] = "TNM",
        ["Indian Traditional"] = "ITR",
        ["Vessels"] = "VSL", ["Vessel"] = "VSL",
        ["Cufflinks Set"] = "CFS",
    };

    private static readonly Dictionary<string, string> _subCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Solitaire Ring"] = "SLT", ["Solitaire"] = "SLT",
        ["Band Ring"] = "BND", ["Band"] = "BND",
        ["Cocktail Ring"] = "CKT", ["Cocktail"] = "CKT",
        ["Eternity Ring"] = "ETR", ["Eternity"] = "ETR",
        ["Stud Earring"] = "STD", ["Stud"] = "STD",
        ["Drop Earring"] = "DRP", ["Drop"] = "DRP",
        ["Hoop Earring"] = "HOP", ["Hoop"] = "HOP",
        ["Chandelier"] = "CDL",
        ["Chain Necklace"] = "CCN",
        ["Pendant Necklace"] = "PLN",
        ["Choker"] = "CHK",
        ["Simple Pendant"] = "SMP",
        ["Locket Pendant"] = "LKT",
        ["Statement"] = "STM",
        ["Layered"] = "LYD",
        ["Tennis"] = "TNS",
        ["Charm"] = "CHM",
        ["Cuff"] = "CUF",
        ["Beaded"] = "BDD",
    };

    private static string SkuCode(string? name, Dictionary<string, string> map)
    {
        if (string.IsNullOrWhiteSpace(name)) return "GEN";
        if (map.TryGetValue(name.Trim(), out var code)) return code;
        // Derive: take first 3 alpha chars of the first word (uppercase)
        var letters = name.ToUpperInvariant().Where(char.IsLetter).Take(3).ToArray();
        return letters.Length == 3 ? new string(letters) : new string(letters).PadRight(3, 'X');
    }

    public async Task<string> GenerateNextSKUAsync(
        Guid tenantId, string? categoryName = null, string? subcategoryName = null,
        CancellationToken ct = default)
    {
        var catCode = SkuCode(categoryName, _catCodes);
        var subCode = SkuCode(subcategoryName, _subCodes);
        var prefix  = $"DVN-{catCode}-{subCode}-";

        var tid = new TenantId(tenantId);
        var lastSku = await db.DesignMasters
            .Where(d => d.TenantId == tid && d.SKUNumber.StartsWith(prefix))
            .OrderByDescending(d => d.SKUNumber)
            .Select(d => d.SKUNumber)
            .FirstOrDefaultAsync(ct);

        int next = 1;
        if (lastSku is not null && int.TryParse(lastSku[prefix.Length..], out int parsed))
            next = parsed + 1;

        return $"{prefix}{next:D5}";
    }

    // ── Child entity: Stones ─────────────────────────────────────
    public async Task<DesignStone> AddStoneAsync(DesignStone stone, CancellationToken ct = default)
    {
        db.DesignStones.Add(stone);
        await db.SaveChangesAsync(ct);
        return stone;
    }

    public async Task RemoveStoneAsync(Guid stoneId, Guid tenantId, CancellationToken ct = default)
    {
        var s = await db.DesignStones
            .Join(db.DesignMasters, s => s.DesignId, d => d.Id, (s, d) => new { s, d })
            .Where(x => x.s.Id == stoneId && x.d.TenantId == new TenantId(tenantId))
            .Select(x => x.s)
            .FirstOrDefaultAsync(ct);
        if (s is not null) { db.DesignStones.Remove(s); await db.SaveChangesAsync(ct); }
    }

    // ── Child entity: Metals ─────────────────────────────────────
    public async Task<DesignMetal> AddMetalAsync(DesignMetal metal, CancellationToken ct = default)
    {
        db.DesignMetals.Add(metal);
        await db.SaveChangesAsync(ct);
        return metal;
    }

    public async Task RemoveMetalAsync(Guid metalId, Guid tenantId, CancellationToken ct = default)
    {
        var m = await db.DesignMetals
            .Join(db.DesignMasters, m => m.DesignId, d => d.Id, (m, d) => new { m, d })
            .Where(x => x.m.Id == metalId && x.d.TenantId == new TenantId(tenantId))
            .Select(x => x.m)
            .FirstOrDefaultAsync(ct);
        if (m is not null) { db.DesignMetals.Remove(m); await db.SaveChangesAsync(ct); }
    }

    // ── Child entity: Findings ───────────────────────────────────
    public async Task<DesignFinding> AddFindingAsync(DesignFinding finding, CancellationToken ct = default)
    {
        db.DesignFindings.Add(finding);
        await db.SaveChangesAsync(ct);
        return finding;
    }

    public async Task RemoveFindingAsync(Guid findingId, Guid tenantId, CancellationToken ct = default)
    {
        var f = await db.DesignFindings
            .Join(db.DesignMasters, f => f.DesignId, d => d.Id, (f, d) => new { f, d })
            .Where(x => x.f.Id == findingId && x.d.TenantId == new TenantId(tenantId))
            .Select(x => x.f)
            .FirstOrDefaultAsync(ct);
        if (f is not null) { db.DesignFindings.Remove(f); await db.SaveChangesAsync(ct); }
    }

    // ── Child entity: Images ─────────────────────────────────────
    public async Task<DesignImage> AddImageAsync(DesignImage image, CancellationToken ct = default)
    {
        db.DesignImages.Add(image);
        await db.SaveChangesAsync(ct);
        return image;
    }

    public async Task RemoveImageAsync(Guid imageId, Guid tenantId, CancellationToken ct = default)
    {
        var img = await db.DesignImages
            .Join(db.DesignMasters, i => i.DesignId, d => d.Id, (i, d) => new { i, d })
            .Where(x => x.i.Id == imageId && x.d.TenantId == new TenantId(tenantId))
            .Select(x => x.i)
            .FirstOrDefaultAsync(ct);
        if (img is not null) { db.DesignImages.Remove(img); await db.SaveChangesAsync(ct); }
    }

    // ── Child entity: Dimensions (upsert — one per design) ───────
    public async Task SetDimensionAsync(DesignDimension dim, CancellationToken ct = default)
    {
        var existing = await db.DesignDimensions
            .FirstOrDefaultAsync(d => d.DesignId == dim.DesignId, ct);
        if (existing is null)
            db.DesignDimensions.Add(dim);
        else
        {
            existing.Update(dim.DimensionType, dim.Size, dim.Width, dim.Height,
                dim.Thickness, dim.Length, dim.InnerDiameter, dim.OuterDiameter);
        }
        await db.SaveChangesAsync(ct);
    }

    private static string StatusLabel(int s) => s switch
    {
        1 => "Created", 2 => "Confirmed", 3 => "Rectification", 5 => "Active", _ => "Unknown"
    };
}
