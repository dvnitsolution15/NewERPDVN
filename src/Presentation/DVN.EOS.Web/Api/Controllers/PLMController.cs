using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DVN.EOS.PLM.Application;
using DVN.EOS.PLM.Application.DTOs;
using DVN.EOS.PLM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

/// <summary>
/// DVN Design Master API â€” route api/v1/designs
/// </summary>
[Route("api/v1/designs")]
public class DesignMasterController(
    IDesignMasterRepository repo,
    EosDbContext db,
    ICurrentUserService currentUser) : BaseApiController
{
    // â”€â”€ List / Search â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpGet]
    [RequirePermission(PermissionCodes.PLM.DesignsView)]
    public async Task<IActionResult> GetDesigns(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] int? status = null,
        CancellationToken ct = default)
    {
        var (items, total) = await repo.GetPagedAsync(
            currentUser.TenantId.Value, page, pageSize, search, categoryId, status, ct);
        return ApiOk(new { Items = items, Total = total, Page = page, PageSize = pageSize, TotalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    // â”€â”€ Get by ID â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpGet("{id:guid}")]
    [RequirePermission(PermissionCodes.PLM.DesignsView)]
    public async Task<IActionResult> GetDesign(Guid id, CancellationToken ct = default)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value, ct);
        if (design is null) return ApiNotFound("Design", id);
        return ApiOk(ToDetailDto(design));
    }

    // â”€â”€ Get by SKU â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpGet("sku/{sku}")]
    [RequirePermission(PermissionCodes.PLM.DesignsView)]
    public async Task<IActionResult> GetDesignBySku(string sku, CancellationToken ct = default)
    {
        var design = await repo.GetBySKUAsync(sku, currentUser.TenantId.Value, ct);
        if (design is null) return ApiNotFound("Design", sku);
        return ApiOk(ToDetailDto(design));
    }

    // â”€â”€ Create â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost]
    [RequirePermission(PermissionCodes.PLM.DesignsCreate)]
    public async Task<IActionResult> CreateDesign([FromBody] CreateDesignRequest body, CancellationToken ct = default)
    {
        if (body is null) return BadRequest(new { error = "Request body required." });

        var sku = await repo.GenerateNextSKUAsync(currentUser.TenantId.Value,
            body.CategoryName, body.SubcategoryName, ct);

        var design = DesignMaster.Create(
            tenantId: currentUser.TenantId.Value,
            skuNumber: sku,
            categoryId: body.CategoryId,
            categoryName: body.CategoryName,
            subcategoryId: body.SubcategoryId,
            subcategoryName: body.SubcategoryName,
            waxWeight: body.WaxWeight,
            isExclusiveClient: false,
            exclusiveClientName: null,
            masterDyeNumber: body.MasterDyeNumber,
            mainTextureId: body.MainTextureId,
            mainTextureName: body.MainTextureName,
            subTextureId: body.SubTextureId,
            subTextureName: body.SubTextureName,
            title: body.Title,
            description: body.Description,
            tags: body.Tags,
            createdBy: currentUser.UserId.Value);

        await repo.SaveAsync(design, ct);
        return ApiCreated(ToDetailDto(design));
    }

    // â”€â”€ Update Basic Info â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPut("{id:guid}")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> UpdateDesign(Guid id, [FromBody] UpdateDesignRequest body, CancellationToken ct = default)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value, ct);
        if (design is null) return ApiNotFound("Design", id);

        design.Update(
            body.CategoryId, body.CategoryName,
            body.SubcategoryId, body.SubcategoryName,
            body.WaxWeight,
            design.IsExclusiveClient, design.ExclusiveClientName,
            body.MasterDyeNumber,
            body.MainTextureId, body.MainTextureName,
            body.SubTextureId, body.SubTextureName,
            body.Title, body.Description, body.Tags,
            currentUser.UserId.Value);

        await repo.SaveAsync(design, ct);
        return ApiOk(ToDetailDto(design));
    }

    // â”€â”€ Status: Confirm (1â†’2) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/confirm")]
    [RequirePermission(PermissionCodes.PLM.DesignsApprove)]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct = default)
        => await TransitionStatus(id, d => d.Confirm(currentUser.UserId.Value), ct);

    // â”€â”€ Status: Activate (2â†’5) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/activate")]
    [RequirePermission(PermissionCodes.PLM.DesignsApprove)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct = default)
        => await TransitionStatus(id, d => d.Activate(currentUser.UserId.Value), ct);

    // â”€â”€ Status: Rectify (â†’3) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/rectify")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> Rectify(Guid id, CancellationToken ct = default)
        => await TransitionStatus(id, d => d.SetToRectification(currentUser.UserId.Value), ct);

    // â”€â”€ Add Stone â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/stones")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> AddStone(Guid id, [FromBody] AddStoneRequest body, CancellationToken ct = default)
    {
        if (!await DesignExists(id, ct)) return ApiNotFound("Design", id);
        var stone = DesignStone.Create(id, body.StoneId, body.StoneName,
            body.ShapeId, body.ShapeName, body.SizeId, body.SizeName,
            body.ColorId, body.ColorName, body.ClarityId, body.ClarityName,
            body.Quantity, body.IsDefault, body.Sequence > 0 ? body.Sequence : 1);
        await repo.AddStoneAsync(stone, ct);
        return ApiCreated(new DesignStoneDto(stone.Id, stone.StoneId, stone.StoneName,
            stone.ShapeName, stone.SizeName, stone.ColorName, stone.ClarityName,
            stone.Quantity, stone.IsDefault, stone.Sequence));
    }

    // â”€â”€ Remove Stone â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpDelete("{id:guid}/stones/{stoneId:guid}")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> RemoveStone(Guid id, Guid stoneId, CancellationToken ct = default)
    {
        await repo.RemoveStoneAsync(stoneId, currentUser.TenantId.Value, ct);
        return ApiNoContent();
    }

    // â”€â”€ Add Metal â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/metals")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> AddMetal(Guid id, [FromBody] AddMetalRequest body, CancellationToken ct = default)
    {
        if (!await DesignExists(id, ct)) return ApiNotFound("Design", id);
        var metal = DesignMetal.Create(id, body.MetalId, body.MetalName,
            body.KaratId, body.KaratName, body.ToneId, body.ToneName,
            body.IsDefault, body.Sequence > 0 ? body.Sequence : 1);
        await repo.AddMetalAsync(metal, ct);
        return ApiCreated(new DesignMetalDto(metal.Id, metal.MetalId, metal.MetalName,
            metal.KaratName, metal.ToneName, metal.IsDefault, metal.Sequence));
    }

    // â”€â”€ Remove Metal â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpDelete("{id:guid}/metals/{metalId:guid}")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> RemoveMetal(Guid id, Guid metalId, CancellationToken ct = default)
    {
        await repo.RemoveMetalAsync(metalId, currentUser.TenantId.Value, ct);
        return ApiNoContent();
    }

    // â”€â”€ Add Finding â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/findings")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> AddFinding(Guid id, [FromBody] AddFindingRequest body, CancellationToken ct = default)
    {
        if (!await DesignExists(id, ct)) return ApiNotFound("Design", id);
        var finding = DesignFinding.Create(id, body.FindingType, body.Description,
            body.Quantity, body.UOM, body.Sequence > 0 ? body.Sequence : 1);
        await repo.AddFindingAsync(finding, ct);
        return ApiCreated(new DesignFindingDto(finding.Id, finding.FindingType, finding.Description,
            finding.Quantity, finding.UOM, finding.Sequence));
    }

    // â”€â”€ Remove Finding â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpDelete("{id:guid}/findings/{findingId:guid}")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> RemoveFinding(Guid id, Guid findingId, CancellationToken ct = default)
    {
        await repo.RemoveFindingAsync(findingId, currentUser.TenantId.Value, ct);
        return ApiNoContent();
    }

    // â”€â”€ Set/Update Dimension â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/dimensions")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> SetDimension(Guid id, [FromBody] SetDimensionRequest body, CancellationToken ct = default)
    {
        if (!await DesignExists(id, ct)) return ApiNotFound("Design", id);
        if (!Enum.TryParse(body.DimensionType, true, out DesignDimensionType dimType))
            return BadRequest(new { error = $"Invalid DimensionType '{body.DimensionType}'." });
        var dim = DesignDimension.Create(id, dimType, body.Size,
            body.Width, body.Height, body.Thickness,
            body.Length, body.InnerDiameter, body.OuterDiameter);
        await repo.SetDimensionAsync(dim, ct);
        return ApiOk(new DesignDimensionDto(dim.Id, dim.DimensionType.ToString(), dim.Size,
            dim.Width, dim.Height, dim.Thickness, dim.Length, dim.InnerDiameter, dim.OuterDiameter));
    }

    // â”€â”€ Add Image â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [HttpPost("{id:guid}/images")]
    [HttpPost("{id:guid}/images")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> AddImage(Guid id, [FromBody] AddImageRequest body, CancellationToken ct = default)
    {
        if (!await DesignExists(id, ct)) return ApiNotFound("Design", id);
        if (!Enum.TryParse(body.MediaType, true, out DesignMediaType mediaType))
            return BadRequest(new { error = "Invalid MediaType: " + body.MediaType });
        var image = DesignImage.Create(id, mediaType, body.FileName, body.BlobUrl,
            body.IsMain, body.Sequence > 0 ? body.Sequence : 1, currentUser.UserId.Value);
        await repo.AddImageAsync(image, ct);
        return ApiCreated(new DesignImageDto(image.Id, image.MediaType.ToString(),
            image.FileName, image.BlobUrl, image.IsMain, image.Sequence));
    }

    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    [RequirePermission(PermissionCodes.PLM.DesignsEdit)]
    public async Task<IActionResult> RemoveImage(Guid id, Guid imageId, CancellationToken ct = default)
    {
        await repo.RemoveImageAsync(imageId, currentUser.TenantId.Value, ct);
        return ApiNoContent();
    }

    private async Task<bool> DesignExists(Guid id, CancellationToken ct) =>
        await db.DesignMasters.AnyAsync(d => d.Id == id && !d.IsDeleted, ct);

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private async Task<IActionResult> TransitionStatus(Guid id, Action<DesignMaster> transition, CancellationToken ct)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value, ct);
        if (design is null) return ApiNotFound("Design", id);
        try
        {
            transition(design);
            await repo.SaveAsync(design, ct);
            return ApiOk(new { design.Id, design.SKUNumber, design.Status, StatusLabel = DesignMaster.GetStatusLabel(design.Status) });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private static DesignDetailDto ToDetailDto(DesignMaster d) => new(
        d.Id, d.SKUNumber,
        d.CategoryId, d.CategoryName,
        d.SubcategoryId, d.SubcategoryName,
        d.WaxWeight, d.MasterDyeNumber,
        d.MainTextureId, d.MainTextureName,
        d.SubTextureId, d.SubTextureName,
        d.Status, DesignMaster.GetStatusLabel(d.Status),
        d.Title, d.Description, d.Tags,
        d.Stones.Select(s => new DesignStoneDto(s.Id, s.StoneId, s.StoneName,
            s.ShapeName, s.SizeName, s.ColorName, s.ClarityName, s.Quantity, s.IsDefault, s.Sequence)).ToList(),
        d.Metals.Select(m => new DesignMetalDto(m.Id, m.MetalId, m.MetalName,
            m.KaratName, m.ToneName, m.IsDefault, m.Sequence)).ToList(),
        d.Findings.Select(f => new DesignFindingDto(f.Id, f.FindingType, f.Description,
            f.Quantity, f.UOM, f.Sequence)).ToList(),
        d.Images.Select(i => new DesignImageDto(i.Id, i.MediaType.ToString(),
            i.FileName, i.BlobUrl, i.IsMain, i.Sequence)).ToList(),
        d.Dimensions.Select(dim => new DesignDimensionDto(dim.Id, dim.DimensionType.ToString(),
            dim.Size, dim.Width, dim.Height, dim.Thickness, dim.Length, dim.InnerDiameter, dim.OuterDiameter))
            .FirstOrDefault());
}

// â”€â”€ Request models â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
public record CreateDesignRequest(
    int CategoryId, string CategoryName,
    int SubcategoryId, string SubcategoryName,
    decimal WaxWeight, string? MasterDyeNumber,
    int? MainTextureId, string? MainTextureName,
    int? SubTextureId, string? SubTextureName,
    string? Title, string? Description, string? Tags);

public record UpdateDesignRequest(
    int CategoryId, string CategoryName,
    int SubcategoryId, string SubcategoryName,
    decimal WaxWeight, string? MasterDyeNumber,
    int? MainTextureId, string? MainTextureName,
    int? SubTextureId, string? SubTextureName,
    string? Title, string? Description, string? Tags);

public record AddStoneRequest(int StoneId, string StoneName, int ShapeId, string ShapeName, int SizeId, string SizeName, int ColorId, string ColorName, int ClarityId, string ClarityName, decimal Quantity, bool IsDefault, int Sequence = 1);

public record AddMetalRequest(int MetalId, string MetalName, int KaratId, string KaratName, int ToneId, string ToneName, bool IsDefault, int Sequence = 1);

public record AddFindingRequest(string FindingType, string? Description, decimal Quantity, string UOM, int Sequence = 1);

public record SetDimensionRequest(string DimensionType,
    string? Size,
    decimal? Width, decimal? Height, decimal? Thickness,
    decimal? Length, decimal? InnerDiameter, decimal? OuterDiameter);

public record AddImageRequest(string MediaType, string FileName, string? BlobUrl, bool IsMain, int Sequence = 1);

// Shared request record â€” used by Commercial, Costing, MES controllers in the same namespace
public record RejectRequest(string Reason);




