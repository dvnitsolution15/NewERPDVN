using DVN.EOS.Quality.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Quality;

[Authorize]
public class InspectionsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<QualityInspection> Inspections { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int FailCount { get; private set; }
    public int PendingIQCCount { get; private set; }
    public int PendingFinalQCCount { get; private set; }
    public int OpenCAPACount { get; private set; }

    [FromQuery] public string? TypeFilter { get; set; }
    [FromQuery] public string? ResultFilter { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.QualityInspections.Include(i => i.Defects)
            .Where(i => i.TenantId == currentUser.TenantId);

        if (!string.IsNullOrWhiteSpace(TypeFilter))
            q = q.Where(i => i.InspectionType.ToString() == TypeFilter);
        if (!string.IsNullOrWhiteSpace(ResultFilter))
            q = q.Where(i => i.OverallResult.ToString() == ResultFilter);

        TotalCount = await q.CountAsync();
        Inspections = await q.OrderByDescending(i => i.InspectionDate)
            .Skip((Page - 1) * 25).Take(25).ToListAsync();

        var startOfMonth = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        FailCount = await db.QualityInspections
            .Where(i => i.TenantId == currentUser.TenantId &&
                       i.InspectionDate >= startOfMonth &&
                       i.OverallResult == InspectionResult.Fail)
            .CountAsync();

        OpenCAPACount = await db.CAPAs
            .Where(c => c.TenantId == currentUser.TenantId && c.Status != CAPAStatus.Closed)
            .CountAsync();

        PendingIQCCount = 0;  // Will be calculated from GRNs pending IQC
        PendingFinalQCCount = await db.ProductionOrders
            .Where(o => o.TenantId == currentUser.TenantId &&
                       o.Status == DVN.EOS.MES.Domain.ProductionOrderStatus.AwaitingQC)
            .CountAsync();
    }
}
