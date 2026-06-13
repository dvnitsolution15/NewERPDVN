using System.Text.Json;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Categories;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterCategory> Categories { get; set; } = new();
    public List<MasterSubcategory> Subcategories { get; set; } = new();
    public string SubcategoriesJson { get; set; } = "[]";
    public string CategoriesJson { get; set; } = "[]";
    public int RetCat { get; private set; }

    private static readonly JsonSerializerOptions _camel = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task OnGetAsync()
    {
        RetCat = TempData.TryGetValue("RetCat", out var rc) && rc is not null
            ? int.TryParse(rc.ToString(), out var i) ? i : 0
            : 0;
        Categories    = await db.MasterCategories.OrderBy(c => c.DisplayOrder).ThenBy(c => c.CategoryName).ToListAsync();
        Subcategories = await db.MasterSubcategories.OrderBy(s => s.CategoryId).ThenBy(s => s.DisplayOrder).ToListAsync();
        SubcategoriesJson = JsonSerializer.Serialize(Subcategories.Select(s => new
        {
            s.SubcategoryId, s.CategoryId, s.SubcategoryName, s.DisplayOrder, s.IsActive
        }), _camel);
        CategoriesJson = JsonSerializer.Serialize(
            Categories.Select(c => new { c.CategoryId, c.CategoryName }), _camel);
    }

    public async Task<IActionResult> OnPostAddCategoryAsync(string categoryName, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(categoryName)) { TempData["Error"] = "Category name is required."; return RedirectToPage(); }
        if (await db.MasterCategories.AnyAsync(c => c.CategoryName == categoryName.Trim())) { TempData["Error"] = $"Category '{categoryName}' already exists."; return RedirectToPage(); }
        db.MasterCategories.Add(new MasterCategory { CategoryName = categoryName.Trim(), DisplayOrder = displayOrder, IsActive = true, CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Category '{categoryName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSubcategoryAsync(int categoryId, string subcategoryName, int subDisplayOrder)
    {
        if (categoryId <= 0 || string.IsNullOrWhiteSpace(subcategoryName)) { TempData["Error"] = "Select a category and provide a name."; return RedirectToPage(); }
        if (await db.MasterSubcategories.AnyAsync(s => s.CategoryId == categoryId && s.SubcategoryName == subcategoryName.Trim())) { TempData["Error"] = $"Subcategory '{subcategoryName}' already exists."; return RedirectToPage(); }
        db.MasterSubcategories.Add(new MasterSubcategory { CategoryId = categoryId, SubcategoryName = subcategoryName.Trim(), DisplayOrder = subDisplayOrder, IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Subcategory '{subcategoryName}' added.";
        TempData["RetCat"] = categoryId;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditCategoryAsync(int id, string categoryName, int displayOrder)
    {
        var cat = await db.MasterCategories.FindAsync(id);
        if (cat == null) { TempData["Error"] = "Category not found."; return RedirectToPage(); }
        cat.CategoryName = categoryName.Trim();
        cat.DisplayOrder = displayOrder;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Category '{categoryName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleCategoryAsync(int id)
    {
        var cat = await db.MasterCategories.FindAsync(id);
        if (cat == null) { TempData["Error"] = "Category not found."; return RedirectToPage(); }
        cat.IsActive = !cat.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Category '{cat.CategoryName}' {(cat.IsActive ? "activated" : "deactivated")}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditSubcategoryAsync(int id, string subcategoryName, int subDisplayOrder, int retCat)
    {
        var sub = await db.MasterSubcategories.FindAsync(id);
        if (sub == null) { TempData["Error"] = "Subcategory not found."; return RedirectToPage(); }
        sub.SubcategoryName = subcategoryName.Trim();
        sub.DisplayOrder = subDisplayOrder;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Subcategory '{subcategoryName}' updated.";
        TempData["RetCat"] = retCat;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleSubcategoryAsync(int id, int retCat)
    {
        var sub = await db.MasterSubcategories.FindAsync(id);
        if (sub == null) { TempData["Error"] = "Subcategory not found."; return RedirectToPage(); }
        sub.IsActive = !sub.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Subcategory '{sub.SubcategoryName}' {(sub.IsActive ? "activated" : "deactivated")}.";
        TempData["RetCat"] = retCat;
        return RedirectToPage();
    }
}
