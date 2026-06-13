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
public class EditModel(
    IDesignMasterRepository repo,
    ICurrentUserService currentUser,
    EosDbContext db) : PageModel
{
    public string? SKUNumber { get; private set; }
    public int CurrentStatus { get; private set; }
    public List<MasterCategory> Categories { get; private set; } = new();
    public List<MasterSubcategory> Subcategories { get; private set; } = new();
    public List<string> ExistingClientNames { get; private set; } = new();

    [BindProperty, Required] public int CategoryId { get; set; }
    [BindProperty, Required] public string CategoryName { get; set; } = default!;
    [BindProperty, Required] public int SubcategoryId { get; set; }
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

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        await LoadMasterDataAsync();
        SKUNumber = design.SKUNumber;
        CurrentStatus = design.Status;
        CategoryId = design.CategoryId;
        CategoryName = design.CategoryName;
        SubcategoryId = design.SubcategoryId;
        SubcategoryName = design.SubcategoryName;
        WaxWeight = design.WaxWeight;
        IsExclusiveClient = design.IsExclusiveClient;
        ExclusiveClientName = design.ExclusiveClientName;
        MasterDyeNumber = design.MasterDyeNumber;
        MainTextureId = design.MainTextureId;
        MainTextureName = design.MainTextureName;
        SubTextureId = design.SubTextureId;
        SubTextureName = design.SubTextureName;
        Title = design.Title;
        Description = design.Description;
        Tags = design.Tags;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id)
    {
        var design = await repo.GetByIdAsync(id, currentUser.TenantId.Value);
        if (design is null) return NotFound();

        SKUNumber = design.SKUNumber;
        CurrentStatus = design.Status;

        if (!ModelState.IsValid)
        {
            await LoadMasterDataAsync();
            return Page();
        }

        design.Update(
            CategoryId, CategoryName,
            SubcategoryId, SubcategoryName,
            WaxWeight,
            IsExclusiveClient, IsExclusiveClient ? ExclusiveClientName : null,
            MasterDyeNumber,
            MainTextureId, MainTextureName,
            SubTextureId, SubTextureName,
            Title, Description, Tags,
            currentUser.UserId.Value);

        await repo.SaveAsync(design);
        TempData["Success"] = "Design updated.";
        return RedirectToPage("Detail", new { id });
    }

    private async Task LoadMasterDataAsync()
    {
        Categories = await db.MasterCategories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();
        Subcategories = await db.MasterSubcategories.Where(s => s.IsActive).OrderBy(s => s.CategoryId).ThenBy(s => s.DisplayOrder).ToListAsync();
        ExistingClientNames = await db.SalesQuotations
            .Select(q => q.CustomerName).Distinct().OrderBy(n => n).Take(100).ToListAsync();
    }
}
