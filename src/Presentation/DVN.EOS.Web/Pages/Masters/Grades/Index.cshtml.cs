using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Grades;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterGrade> Grades { get; set; } = new();

    public async Task OnGetAsync()
    {
        Grades = await db.MasterGrades.OrderBy(g => g.DisplayOrder).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddGradeAsync(string gradeCode, string gradeName, string? description, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(gradeCode) || string.IsNullOrWhiteSpace(gradeName)) { TempData["Error"] = "Grade code and name are required."; return RedirectToPage(); }
        if (await db.MasterGrades.AnyAsync(g => g.GradeCode == gradeCode.Trim().ToUpper())) { TempData["Error"] = $"Grade code '{gradeCode}' already exists."; return RedirectToPage(); }
        db.MasterGrades.Add(new MasterGrade { GradeCode = gradeCode.Trim().ToUpper(), GradeName = gradeName.Trim(), Description = description?.Trim(), DisplayOrder = displayOrder, IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Grade '{gradeCode}/{gradeName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditGradeAsync(int id, string gradeName, string? description, int displayOrder)
    {
        var e = await db.MasterGrades.FindAsync(id);
        if (e == null) { TempData["Error"] = "Grade not found."; return RedirectToPage(); }
        e.GradeName = gradeName.Trim();
        e.Description = description?.Trim();
        e.DisplayOrder = displayOrder;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Grade '{e.GradeCode}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleGradeAsync(int id)
    {
        var e = await db.MasterGrades.FindAsync(id);
        if (e == null) { TempData["Error"] = "Grade not found."; return RedirectToPage(); }
        e.IsActive = !e.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Grade '{e.GradeCode}' {(e.IsActive ? "activated" : "deactivated")}.";
        return RedirectToPage();
    }
}
