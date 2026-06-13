using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.HumanResources.Domain;

public enum EmploymentType { Permanent, Contract, Apprentice }
public enum EmployeeStatus { Active, OnLeave, Resigned, Terminated }

public class Employee : AggregateRoot<Guid>
{
    public string EmployeeCode { get; private set; } = default!;
    public Guid? IAMUserId { get; private set; }
    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public string FullName => $"{FirstName} {LastName}";
    public string? DepartmentCode { get; private set; }
    public string? Designation { get; private set; }
    public string? Grade { get; private set; }
    public Guid? ReportingManagerId { get; private set; }
    public DateOnly DateOfJoining { get; private set; }
    public EmploymentType EmploymentType { get; private set; }
    public EmployeeStatus Status { get; private set; }
    public DateOnly? LastWorkingDate { get; private set; }
    public string? PersonalEmail { get; private set; }
    public string? Phone { get; private set; }
    public string? BankAccountNumber { get; private set; }
    public string? BankIFSC { get; private set; }

    private Employee() { }

    public static Employee Create(TenantId tenantId, string code, string firstName, string lastName,
        string? department, string? designation, DateOnly dateOfJoining, EmploymentType empType, UserId createdBy)
    {
        var e = new Employee
        {
            Id = Guid.NewGuid(), TenantId = tenantId, EmployeeCode = code,
            FirstName = firstName, LastName = lastName, DepartmentCode = department,
            Designation = designation, DateOfJoining = dateOfJoining,
            EmploymentType = empType, Status = EmployeeStatus.Active
        };
        e.SetCreated(createdBy);
        return e;
    }

    public void LinkIAMUser(Guid userId, UserId updatedBy)
    {
        IAMUserId = userId; SetUpdated(updatedBy);
    }

    public void Terminate(DateOnly lastWorkingDate, UserId terminatedBy)
    {
        Status = EmployeeStatus.Terminated; LastWorkingDate = lastWorkingDate; SetUpdated(terminatedBy);
    }
}
