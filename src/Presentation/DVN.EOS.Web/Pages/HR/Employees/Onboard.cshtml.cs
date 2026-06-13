using DVN.EOS.HumanResources.Domain;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.HR.Employees;

[Authorize]
public class OnboardModel(EosDbContext db, ICurrentUserService currentUser, ISequenceGenerator sequences) : PageModel
{
    [BindProperty] public string FirstName { get; set; } = "";
    [BindProperty] public string LastName { get; set; } = "";
    [BindProperty] public string? PersonalEmail { get; set; }
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string DepartmentCode { get; set; } = "";
    [BindProperty] public string Designation { get; set; } = "";
    [BindProperty] public string? Grade { get; set; }
    [BindProperty] public DateOnly DateOfJoining { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    [BindProperty] public string EmploymentType { get; set; } = "Permanent";
    [BindProperty] public string? WorkEmail { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName)
            || string.IsNullOrWhiteSpace(DepartmentCode) || string.IsNullOrWhiteSpace(Designation))
        {
            TempData["Error"] = "First Name, Last Name, Department, and Designation are required.";
            return Page();
        }

        if (!Enum.TryParse<EmploymentType>(EmploymentType, out var empType))
            empType = DVN.EOS.HumanResources.Domain.EmploymentType.Permanent;

        var code = await sequences.NextAsync(currentUser.TenantId, "EMP");

        var employee = Employee.Create(
            currentUser.TenantId, code, FirstName.Trim(), LastName.Trim(),
            DepartmentCode, Designation, DateOfJoining, empType, currentUser.UserId);

        db.Employees.Add(employee);

        // Optionally create a system user account
        if (!string.IsNullOrWhiteSpace(WorkEmail))
        {
            var tempPassword = BCrypt.Net.BCrypt.HashPassword($"DVN@{employee.EmployeeCode}2025!", workFactor: 12);
            var user = DVN.EOS.IAM.Domain.User.Create(
                currentUser.TenantId, WorkEmail.Trim(), tempPassword,
                $"{FirstName} {LastName}", DepartmentCode, currentUser.UserId);
            db.Users.Add(user);
            employee.LinkIAMUser(user.Id, currentUser.UserId);
        }

        await db.SaveChangesAsync();

        TempData["Success"] = $"Employee {code} — {FirstName} {LastName} onboarded successfully.";
        return RedirectToPage("/HR/Employees");
    }
}
