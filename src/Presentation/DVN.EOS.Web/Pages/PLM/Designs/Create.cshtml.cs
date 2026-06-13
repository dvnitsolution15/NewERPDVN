using DVN.EOS.PLM.Application;
using DVN.EOS.PLM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace DVN.EOS.Web.Pages.PLM.Designs;

[Authorize]
public class CreateModel(
    IDesignMasterRepository repo,
    ICurrentUserService currentUser,
    EosDbContext db) : PageModel
{
    public string NextSKU { get; private set; } = "DVN-???-???-?????";
    public List<MasterCategory> Categories { get; private set; } = new();
    public List<MasterSubcategory> Subcategories { get; private set; } = new();
    public List<string> ExistingClientNames { get; private set; } = new();

    [BindProperty, Required] public int CategoryId { get; set; }
    [BindProperty, Required] public string CategoryName { get; set; } = default!;
    [BindProperty, Required] public int SubcategoryId { get; set; } = 1;
    [BindProperty, Required] public string SubcategoryName { get; set; } = default!;
    [BindProperty, Required, Range(0.0001, 9999)] public decimal WaxWeight { get; set; }
    [BindProperty] public bool IsExclusiveClient { get; set; }
    [BindProperty] public string? ExclusiveClientName { get; set; }
    [BindProperty] public string? MasterDyeNumber { get; set; }
    [BindProperty] public int? MainTextureId { get; set; }
    [BindProperty] public string? MainTextureName { get; set; }
    [BindProperty] public int? SubTextureId { get; set; }
    [BindProperty] public string? SubTextureName { get; set; }
    [BindProperty] public string? Title { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public string? Tags { get; set; }

    public async Task OnGetAsync() => await LoadMasterDataAsync();

    // AJAX endpoint to preview the next SKU for a given category + subcategory
    public async Task<IActionResult> OnGetNextSkuAsync(string? cat, string? sub)
    {
        var sku = await repo.GenerateNextSKUAsync(currentUser.TenantId.Value, cat, sub);
        return new JsonResult(new { sku });
    }

    // AJAX endpoint to get subcategories for a given categoryId
    public async Task<IActionResult> OnGetSubcategoriesAsync(int categoryId)
    {
        var subs = await db.MasterSubcategories
            .Where(s => s.CategoryId == categoryId && s.IsActive)
            .OrderBy(s => s.DisplayOrder).ThenBy(s => s.SubcategoryName)
            .Select(s => new { s.SubcategoryId, s.SubcategoryName })
            .ToListAsync();
        return new JsonResult(subs);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadMasterDataAsync();
            NextSKU = await repo.GenerateNextSKUAsync(currentUser.TenantId.Value, CategoryName, SubcategoryName);
            return Page();
        }

        var sku = await repo.GenerateNextSKUAsync(currentUser.TenantId.Value, CategoryName, SubcategoryName);

        var design = DesignMaster.Create(
            tenantId: currentUser.TenantId.Value,
            skuNumber: sku,
            categoryId: CategoryId,
            categoryName: CategoryName ?? $"Category {CategoryId}",
            subcategoryId: SubcategoryId,
            subcategoryName: SubcategoryName,
            waxWeight: WaxWeight,
            isExclusiveClient: IsExclusiveClient,
            exclusiveClientName: IsExclusiveClient ? ExclusiveClientName : null,
            masterDyeNumber: MasterDyeNumber,
            mainTextureId: MainTextureId,
            mainTextureName: MainTextureName,
            subTextureId: SubTextureId,
            subTextureName: SubTextureName,
            title: Title,
            description: Description,
            tags: Tags,
            createdBy: currentUser.UserId.Value);

        await repo.SaveAsync(design);

        TempData["Success"] = $"Design {sku} created successfully.";
        return RedirectToPage("Detail", new { id = design.Id });
    }

    private async Task LoadMasterDataAsync()
    {
        Categories = await db.MasterCategories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();
        Subcategories = await db.MasterSubcategories.Where(s => s.IsActive).OrderBy(s => s.CategoryId).ThenBy(s => s.DisplayOrder).ToListAsync();
        ExistingClientNames = await db.SalesQuotations
            .Select(q => q.CustomerName).Distinct().OrderBy(n => n).Take(100).ToListAsync();
    }
}
