using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Workflow.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Workflow;

[Authorize]
public class ApprovalsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<WorkflowInstance> Instances { get; private set; } = new();
    public int PendingCount { get; private set; }

    public async Task OnGetAsync()
    {
        Instances = await db.WorkflowInstances
            .Where(w => w.TenantId == currentUser.TenantId && w.Status == "Running")
            .OrderBy(w => w.InitiatedAt)
            .ToListAsync();
        PendingCount = Instances.Count;
    }

    public async Task<IActionResult> OnPostApproveAsync(Guid instanceId)
    {
        var instance = await db.WorkflowInstances
            .FirstOrDefaultAsync(w => w.Id == instanceId && w.TenantId == currentUser.TenantId);
        if (instance is not null)
        {
            instance.Complete("Approved", currentUser.UserId);
            await db.SaveChangesAsync();
            TempData["Success"] = "Approved successfully.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(Guid instanceId)
    {
        var instance = await db.WorkflowInstances
            .FirstOrDefaultAsync(w => w.Id == instanceId && w.TenantId == currentUser.TenantId);
        if (instance is not null)
        {
            instance.Complete("Rejected", currentUser.UserId);
            await db.SaveChangesAsync();
            TempData["Success"] = "Rejected.";
        }
        return RedirectToPage();
    }
}
