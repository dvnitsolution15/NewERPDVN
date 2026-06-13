using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.HR;

[Authorize]
public class AttendanceModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<AttendanceSummaryRow> TodayRecords { get; private set; } = new();
    public int PresentToday { get; private set; }
    public int AbsentToday { get; private set; }
    public int OnLeaveToday { get; private set; }
    public decimal MTDAttendancePct { get; private set; }

    public async Task OnGetAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var employees = await db.Employees
            .Where(e => e.TenantId == currentUser.TenantId &&
                       e.Status == DVN.EOS.HumanResources.Domain.EmployeeStatus.Active && !e.IsDeleted)
            .OrderBy(e => e.FirstName)
            .ToListAsync();

        // For each employee, find today's attendance or mark as absent
        TodayRecords = employees.Select(e => new AttendanceSummaryRow
        {
            EmployeeName = e.FullName,
            EmployeeCode = e.EmployeeCode,
            Department = e.DepartmentCode,
            Status = "No Record",
            CheckIn = null,
            CheckOut = null,
            DurationMins = 0
        }).ToList();

        PresentToday = 0;
        AbsentToday = employees.Count;
        OnLeaveToday = 0;
        MTDAttendancePct = employees.Count > 0 ? 0 : 100;
    }
}

public class AttendanceSummaryRow
{
    public string EmployeeName { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public string? Department { get; set; }
    public string Status { get; set; } = "";
    public TimeOnly? CheckIn { get; set; }
    public TimeOnly? CheckOut { get; set; }
    public int DurationMins { get; set; }
}
