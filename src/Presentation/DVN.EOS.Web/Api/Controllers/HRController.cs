using DVN.EOS.HumanResources.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/hr")]
public class HRController(EosDbContext db, ICurrentUserService currentUser, ISequenceGenerator sequences) : BaseApiController
{
    // ── Employees ─────────────────────────────────────────────
    [HttpGet("employees")]
    [RequirePermission(PermissionCodes.HR.EmployeesView)]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] string? search = null, [FromQuery] string? department = null,
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var q = db.Employees.Where(e => e.TenantId == currentUser.TenantId && !e.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => e.FirstName.Contains(search) || e.LastName.Contains(search) || e.EmployeeCode.Contains(search));
        if (!string.IsNullOrWhiteSpace(department))
            q = q.Where(e => e.DepartmentCode == department);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EmployeeStatus>(status, out var s))
            q = q.Where(e => e.Status == s);

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new { e.Id, e.EmployeeCode, e.FirstName, e.LastName, FullName = e.FirstName + " " + e.LastName, e.DepartmentCode, e.Designation, e.Grade, e.DateOfJoining, e.EmploymentType, e.Status })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("employees/{id:guid}")]
    [RequirePermission(PermissionCodes.HR.EmployeesView)]
    public async Task<IActionResult> GetEmployee(Guid id, CancellationToken ct = default)
    {
        var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId && !x.IsDeleted, ct);
        if (e is null) return ApiNotFound("Employee", id);
        return ApiOk(new { e.Id, e.EmployeeCode, e.FirstName, e.LastName, FullName = e.FullName, e.DepartmentCode, e.Designation, e.Grade, e.ReportingManagerId, e.DateOfJoining, e.EmploymentType, e.Status, e.IAMUserId, e.Phone, e.CreatedAt });
    }

    [HttpPost("employees")]
    [RequirePermission(PermissionCodes.HR.EmployeesCreate)]
    public async Task<IActionResult> OnboardEmployee([FromBody] CreateEmployeeRequest req, CancellationToken ct = default)
    {
        var code = await sequences.NextAsync(currentUser.TenantId, "EMP", ct);
        if (!Enum.TryParse<EmploymentType>(req.EmploymentType ?? "Permanent", out var empType))
            empType = EmploymentType.Permanent;

        var employee = Employee.Create(currentUser.TenantId, code, req.FirstName, req.LastName,
            req.DepartmentCode, req.Designation, req.DateOfJoining, empType, currentUser.UserId);

        db.Employees.Add(employee);
        await db.SaveChangesAsync(ct);
        return ApiCreated(new { employee.Id, employee.EmployeeCode, FullName = employee.FullName });
    }

    [HttpPut("employees/{id:guid}")]
    [RequirePermission(PermissionCodes.HR.EmployeesEdit)]
    public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] UpdateEmployeeRequest req, CancellationToken ct = default)
    {
        var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (e is null) return ApiNotFound("Employee", id);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { e.Id });
    }

    [HttpPost("employees/{id:guid}/terminate")]
    [RequirePermission(PermissionCodes.HR.EmployeesTerminate)]
    public async Task<IActionResult> TerminateEmployee(Guid id, [FromBody] TerminateRequest req, CancellationToken ct = default)
    {
        var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (e is null) return ApiNotFound("Employee", id);
        if (e.Status == EmployeeStatus.Terminated) return ApiConflict("Employee already terminated.");
        e.Terminate(req.LastWorkingDate, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    // ── Skills ────────────────────────────────────────────────
    [HttpGet("employees/skills-matrix")]
    [RequirePermission(PermissionCodes.HR.SkillsView)]
    public async Task<IActionResult> GetSkillsMatrix(CancellationToken ct = default)
    {
        var employees = await db.Employees
            .Where(e => e.TenantId == currentUser.TenantId && e.Status == EmployeeStatus.Active && !e.IsDeleted)
            .Select(e => new { e.Id, FullName = e.FirstName + " " + e.LastName, e.DepartmentCode, e.Designation })
            .ToListAsync(ct);
        return ApiOk(employees);
    }

    // ── Attendance ────────────────────────────────────────────
    [HttpGet("attendance")]
    [RequirePermission(PermissionCodes.HR.AttendanceView)]
    public async Task<IActionResult> GetAttendance(
        [FromQuery] Guid? employeeId = null, [FromQuery] DateOnly? date = null,
        [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var today = date ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // Return employees for the date
        var employees = await db.Employees
            .Where(e => e.TenantId == currentUser.TenantId && e.Status == EmployeeStatus.Active && !e.IsDeleted)
            .Select(e => new
            {
                e.Id,
                e.EmployeeCode,
                FullName = e.FirstName + " " + e.LastName,
                e.DepartmentCode,
                AttendanceStatus = "No Record"
            })
            .OrderBy(e => e.FullName)
            .Skip((page - 1) * 50).Take(50)
            .ToListAsync(ct);

        return ApiOk(new { Date = today.ToString("yyyy-MM-dd"), Records = employees });
    }
}

public record CreateEmployeeRequest(string FirstName, string LastName, string? DepartmentCode, string? Designation, DateOnly DateOfJoining, string? EmploymentType, Guid? ReportingManagerId);
public record UpdateEmployeeRequest(string FirstName, string LastName, string? DepartmentCode, string? Designation);
public record TerminateRequest(DateOnly LastWorkingDate, string? Reason);
