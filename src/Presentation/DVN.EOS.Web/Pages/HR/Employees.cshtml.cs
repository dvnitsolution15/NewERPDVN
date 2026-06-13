using DVN.EOS.HumanResources.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.HR;

[Authorize]
public class EmployeesModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<Employee> Employees { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Department { get; set; }
    [FromQuery] public string? StatusFilter { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.Employees.Where(e => e.TenantId == currentUser.TenantId && !e.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(e => e.FirstName.Contains(Search) || e.LastName.Contains(Search) || e.EmployeeCode.Contains(Search));
        if (!string.IsNullOrWhiteSpace(Department))
            q = q.Where(e => e.DepartmentCode == Department);
        if (!string.IsNullOrWhiteSpace(StatusFilter) && Enum.TryParse<EmployeeStatus>(StatusFilter, out var status))
            q = q.Where(e => e.Status == status);

        TotalCount = await q.CountAsync();
        Employees = await q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Skip((Page - 1) * 24).Take(24).ToListAsync();

        ActiveCount = await db.Employees.CountAsync(e =>
            e.TenantId == currentUser.TenantId &&
            e.Status == EmployeeStatus.Active && !e.IsDeleted);
    }
}
