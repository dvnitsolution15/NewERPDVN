using DVN.EOS.PLM.Application;
using DVN.EOS.PLM.Domain;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using SysIO = global::System.IO;

namespace DVN.EOS.Web.Pages.PLM.Designs;

[Authorize]
public class DetailModel(
    IDesignMasterRepository repo,
    ICurrentUserService currentUser,
    IWebHostEnvironment env) : PageModel
{
    public DesignMaster? Design { get; private set; }

    // ── Add Stone form ────────────────────────────────────────
    [BindProperty] public AddStoneInput Stone { get; set; } = new();
    // ── Add Metal form ────────────────────────────────────────
    [BindProperty] public AddMetalInput Metal { get; set; } = new();
    // ── Add Finding form ─────────────────────────────────────
    [BindProperty] public AddFindingInput Finding { get; set; } = new();
    // ── Add Image form ────────────────────────────────────────
    [BindProperty] public AddImageInput Image { get; set; } = new();
    // ── Set Dimension form ────────────────────────────────────
    [BindProperty] public SetDimensionInput Dimension { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (Design is null) return NotFound();
        return Page();
    }

    // ── Status transitions ────────────────────────────────────
    public async Task<IActionResult> OnPostConfirmAsync(Guid id)
        => await ChangeStatus(id, d => d.Confirm(currentUser.UserId.Value), "Design confirmed.");

    public async Task<IActionResult> OnPostActivateAsync(Guid id)
        => await ChangeStatus(id, d => d.Activate(currentUser.UserId.Value), "Design activated.");

    public async Task<IActionResult> OnPostRectifyAsync(Guid id)
        => await ChangeStatus(id, d => d.SetToRectification(currentUser.UserId.Value), "Design sent for rectification.");

    public async Task<IActionResult> OnPostReconfirmAsync(Guid id)
        => await ChangeStatus(id, d => d.Reconfirm(currentUser.UserId.Value), "Design re-confirmed.");

    public async Task<IActionResult> OnPostDeactivateAsync(Guid id)
        => await ChangeStatus(id, d => d.Deactivate(currentUser.UserId.Value), "Design deactivated.");

    private async Task<IActionResult> ChangeStatus(Guid id, Action<DesignMaster> action, string successMsg)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();
        try
        {
            action(design);
            await repo.SaveAsync(design);
            TempData["Success"] = successMsg;
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToPage(new { id });
    }

    // ── Add Stone ─────────────────────────────────────────────
    public async Task<IActionResult> OnPostAddStoneAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        var stone = design.AddStone(
            Stone.StoneId, Stone.StoneName,
            Stone.ShapeId, Stone.ShapeName,
            Stone.SizeId, Stone.SizeName,
            Stone.ColorId, Stone.ColorName,
            Stone.ClarityId, Stone.ClarityName,
            Stone.Quantity, Stone.IsDefault,
            design.Stones.Count + 1);

        await repo.AddStoneAsync(stone);
        TempData["Success"] = "Stone added.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRemoveStoneAsync(Guid id, Guid stoneId)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();
        design.RemoveStone(stoneId);
        await repo.SaveAsync(design);
        TempData["Success"] = "Stone removed.";
        return RedirectToPage(new { id });
    }

    // ── Add Metal ─────────────────────────────────────────────
    public async Task<IActionResult> OnPostAddMetalAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        var metal = design.AddMetal(
            Metal.MetalId, Metal.MetalName,
            Metal.KaratId, Metal.KaratName,
            Metal.ToneId, Metal.ToneName,
            Metal.IsDefault,
            design.Metals.Count + 1);

        await repo.AddMetalAsync(metal);
        TempData["Success"] = "Metal added.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRemoveMetalAsync(Guid id, Guid metalId)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();
        design.RemoveMetal(metalId);
        await repo.SaveAsync(design);
        TempData["Success"] = "Metal removed.";
        return RedirectToPage(new { id });
    }

    // ── Add Finding ───────────────────────────────────────────
    public async Task<IActionResult> OnPostAddFindingAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        var finding = design.AddFinding(
            Finding.FindingType, Finding.Description,
            Finding.Quantity, Finding.UOM,
            design.Findings.Count + 1);

        await repo.AddFindingAsync(finding);
        TempData["Success"] = "Finding added.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRemoveFindingAsync(Guid id, Guid findingId)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();
        design.RemoveFinding(findingId);
        await repo.SaveAsync(design);
        TempData["Success"] = "Finding removed.";
        return RedirectToPage(new { id });
    }

    // ── Add Image (by URL) ────────────────────────────────────
    public async Task<IActionResult> OnPostAddImageAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        design.AddImage(
            Image.MediaType, Image.FileName, Image.BlobUrl,
            Image.IsMain, design.Images.Count + 1,
            currentUser.UserId.Value);

        await repo.SaveAsync(design);
        TempData["Success"] = "Image added.";
        return RedirectToPage(new { id });
    }

    // ── Upload Image Files ────────────────────────────────────
    public async Task<IActionResult> OnPostUploadImagesAsync(Guid id, List<IFormFile> files, bool isMainFirst)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        if (files is null || files.Count == 0)
        { TempData["Error"] = "No files selected."; return RedirectToPage(new { id }); }

        var webRoot = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
        var folder  = SysIO.Path.Combine(webRoot, "uploads", "designs", id.ToString());

        try { SysIO.Directory.CreateDirectory(folder); }
        catch (Exception ex)
        { TempData["Error"] = $"Upload folder error: {ex.Message}"; return RedirectToPage(new { id }); }

        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "image/jpeg", "image/png", "image/webp", "image/gif" };

        int seq = design.Images.Count;
        int saved = 0;
        bool firstFile = true;

        foreach (var file in files.Take(20))
        {
            if (file.Length == 0 || file.Length > 10 * 1024 * 1024) continue;
            if (!allowed.Contains(file.ContentType)) continue;

            var ext    = SysIO.Path.GetExtension(file.FileName);
            var stored = $"{Guid.NewGuid():N}{ext}";
            var full   = SysIO.Path.Combine(folder, stored);

            try
            {
                await using var fs = SysIO.File.Create(full);
                await file.CopyToAsync(fs);
            }
            catch { continue; }

            bool setMain = isMainFirst && firstFile && !design.Images.Any(i => i.IsMain);
            var image = DesignImage.Create(
                id, DesignMediaType.Image,
                SysIO.Path.GetFileName(file.FileName),
                $"/uploads/designs/{id}/{stored}",
                setMain, ++seq,
                currentUser.UserId.Value);

            await repo.AddImageAsync(image);
            firstFile = false;
            saved++;
        }

        TempData[saved > 0 ? "Success" : "Error"] = saved > 0
            ? $"{saved} image(s) uploaded."
            : "No valid images were uploaded (check file type / size).";
        return RedirectToPage(new { id });
    }

    // ── Remove Image ──────────────────────────────────────────
    public async Task<IActionResult> OnPostRemoveImageAsync(Guid id, Guid imageId)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        var img = design.Images.FirstOrDefault(i => i.Id == imageId);
        if (img?.BlobUrl?.StartsWith("/uploads/") == true)
        {
            var webRoot  = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
            var fullPath = SysIO.Path.Combine(webRoot,
                img.BlobUrl.TrimStart('/').Replace('/', SysIO.Path.DirectorySeparatorChar));
            try { if (SysIO.File.Exists(fullPath)) SysIO.File.Delete(fullPath); } catch { }
        }

        await repo.RemoveImageAsync(imageId, currentUser.TenantId.Value);
        TempData["Success"] = "Image removed.";
        return RedirectToPage(new { id });
    }

    // ── Set Dimension ─────────────────────────────────────────
    public async Task<IActionResult> OnPostSetDimensionAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        design.SetDimension(
            Dimension.DimensionType,
            Dimension.Size,
            Dimension.Width, Dimension.Height, Dimension.Thickness,
            Dimension.Length, Dimension.InnerDiameter, Dimension.OuterDiameter);

        await repo.SaveAsync(design);
        TempData["Success"] = "Dimension saved.";
        return RedirectToPage(new { id });
    }
}

// ── Input Models ──────────────────────────────────────────────
public class AddStoneInput
{
    public int StoneId { get; set; } = 2; // Default: CZ
    public string StoneName { get; set; } = "CZ";
    public int ShapeId { get; set; } = 1;
    public string ShapeName { get; set; } = "Round";
    public int SizeId { get; set; } = 1;
    public string SizeName { get; set; } = "1.5mm";
    public int ColorId { get; set; } = 1;
    public string ColorName { get; set; } = "White";
    public int ClarityId { get; set; } = 3; // Default: Standard
    public string ClarityName { get; set; } = "Standard";
    [Range(0.0001, 99999)] public decimal Quantity { get; set; } = 1;
    public bool IsDefault { get; set; }
}

public class AddMetalInput
{
    public int MetalId { get; set; } = 1;
    public string MetalName { get; set; } = "Gold";
    public int KaratId { get; set; } = 1;
    public string KaratName { get; set; } = "18K";
    public int ToneId { get; set; } = 1;
    public string ToneName { get; set; } = "Yellow";
    public bool IsDefault { get; set; }
}

public class AddFindingInput
{
    [Required] public string FindingType { get; set; } = default!;
    public string? Description { get; set; }
    [Range(0.0001, 99999)] public decimal Quantity { get; set; } = 1;
    public string UOM { get; set; } = "pcs";
}

public class AddImageInput
{
    [Required] public string FileName { get; set; } = default!;
    public string? BlobUrl { get; set; }
    public DesignMediaType MediaType { get; set; } = DesignMediaType.Image;
    public bool IsMain { get; set; }
}

public class SetDimensionInput
{
    public DesignDimensionType DimensionType { get; set; } = DesignDimensionType.Ring;
    public string? Size { get; set; }
    public decimal? Width { get; set; }
    public decimal? Height { get; set; }
    public decimal? Thickness { get; set; }
    public decimal? Length { get; set; }
    public decimal? InnerDiameter { get; set; }
    public decimal? OuterDiameter { get; set; }
}
