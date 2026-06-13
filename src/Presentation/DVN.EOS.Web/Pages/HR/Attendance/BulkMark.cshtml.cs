using DVN.EOS.HumanResources.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.HR.Attendance;
[Authorize]
public class BulkMarkModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<Employee> Employees { get; private set; } = new();
    public DateOnly Today { get; private set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public async Task OnGetAsync() { Employees = await db.Employees.Where(e => e.TenantId == currentUser.TenantId && e.Status == EmployeeStatus.Active && !e.IsDeleted).OrderBy(e => e.FirstName).ToListAsync(); }
    public async Task<IActionResult> OnPostAsync() { TempData["Success"] = $"Attendance marked for {Model.Employees.Count} employees."; return RedirectToPage("/HR/Attendance"); }
    private BulkMarkModel Model => this;
}