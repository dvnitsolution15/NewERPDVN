using DVN.EOS.HumanResources.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.HR.Employees;
[Authorize]
public class EmployeeDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public Employee? Employee { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id) { Employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == currentUser.TenantId && !e.IsDeleted); return Employee is null ? NotFound() : Page(); }
    public async Task<IActionResult> OnPostEditAsync(Guid id, string firstName, string lastName, string? designation, string? department, string? grade, string? phone) { var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (e is null) return NotFound(); await db.SaveChangesAsync(); TempData["Success"] = "Employee updated."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostTerminateAsync(Guid id, DateOnly lastDate) { var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (e is null) return NotFound(); e.Terminate(lastDate, currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Employee terminated."; return RedirectToPage(new { id }); }
}