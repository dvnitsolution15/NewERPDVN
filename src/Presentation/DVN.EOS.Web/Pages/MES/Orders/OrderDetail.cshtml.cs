using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.Commands;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.MES.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.MES.Orders;

[Authorize]
public class OrderDetailModel(
    IProductionOrderRepository productionRepo,
    IMediator mediator,
    ICurrentUserService currentUser,
    EosDbContext db) : PageModel
{
    public ProductionOrderDto? Order { get; private set; }
    public List<JobCardDto> JobCards { get; private set; } = new();
    public int DvnOrderId { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        LoadModel(po);
        return Page();
    }

    // ── Start Job Card ────────────────────────────────────────
    public async Task<IActionResult> OnPostStartJobCardAsync(Guid productionOrderId, Guid jobCardId)
    {
        var result = await mediator.Send(new StartJobCardCommand(
            productionOrderId, jobCardId, Guid.Empty, null, new List<Guid>()));
        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess ? "Stage started." : result.Error;
        return RedirectToPage(new { id = productionOrderId });
    }

    // ── Complete Job Card ─────────────────────────────────────
    public async Task<IActionResult> OnPostCompleteJobCardAsync(Guid productionOrderId, Guid jobCardId, int outputQty)
    {
        var result = await mediator.Send(new CompleteJobCardCommand(
            productionOrderId, jobCardId, outputQty, 0, 0, 0, 0));
        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess ? "Stage completed." : result.Error;
        return RedirectToPage(new { id = productionOrderId });
    }

    // ── Pass QC Checkpoint on individual job card ─────────────
    public async Task<IActionResult> OnPostPassJobCardQCAsync(Guid productionOrderId, Guid jobCardId)
    {
        var po = await productionRepo.GetWithJobCardsAsync(productionOrderId, currentUser.TenantId);
        if (po is null) return NotFound();
        var jc = po.JobCards.FirstOrDefault(j => j.Id == jobCardId);
        if (jc is null) { TempData["Error"] = "Job card not found."; return RedirectToPage(new { id = productionOrderId }); }
        try { jc.PassQCCheckpoint(currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id = productionOrderId }); }
        await productionRepo.SaveAsync(po);
        TempData["Success"] = "QC checkpoint passed — you can now mark the stage Done.";
        return RedirectToPage(new { id = productionOrderId });
    }

    // ── Schedule ──────────────────────────────────────────────
    public async Task<IActionResult> OnPostScheduleAsync(Guid id, DateOnly targetStartDate, DateOnly targetEndDate)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        try { po.Schedule(targetStartDate, targetEndDate, po.Priority, null, currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id }); }
        await productionRepo.SaveAsync(po);
        TempData["Success"] = "Production order scheduled.";
        return RedirectToPage(new { id });
    }

    // ── Place on Hold ─────────────────────────────────────────
    public async Task<IActionResult> OnPostHoldAsync(Guid id, string reason)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        try { po.PlaceOnHold(reason, currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id }); }
        await productionRepo.SaveAsync(po);
        TempData["Success"] = "Production order placed on hold.";
        return RedirectToPage(new { id });
    }

    // ── Release Hold ──────────────────────────────────────────
    public async Task<IActionResult> OnPostReleaseHoldAsync(Guid id)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        try { po.ReleaseHold(currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id }); }
        await productionRepo.SaveAsync(po);
        TempData["Success"] = "Hold released. Production order is back In Progress.";
        return RedirectToPage(new { id });
    }

    // ── QC Pass ───────────────────────────────────────────────
    public async Task<IActionResult> OnPostQCPassAsync(Guid id)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        try { po.MarkQCPassed(currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id }); }
        await productionRepo.SaveAsync(po);
        TempData["Success"] = "QC Passed. Click 'Mark Complete' to finish the order.";
        return RedirectToPage(new { id });
    }

    // ── QC Fail ───────────────────────────────────────────────
    public async Task<IActionResult> OnPostQCFailAsync(Guid id)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        try { po.MarkQCFailed(new[] { "General Defect" }.ToList().AsReadOnly(), currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id }); }
        await productionRepo.SaveAsync(po);
        TempData["Error"] = "QC Failed. Rework required. Use 'Re-submit for QC' after rework.";
        return RedirectToPage(new { id });
    }

    // ── Re-submit for QC after failure ────────────────────────
    public async Task<IActionResult> OnPostResubmitQCAsync(Guid id)
    {
        // Direct EF update — domain has no rework→QC transition method
        var po = await db.ProductionOrders
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == currentUser.TenantId && !p.IsDeleted);
        if (po is null) return NotFound();
        db.Entry(po).Property("Status").CurrentValue = ProductionOrderStatus.AwaitingQC;
        await db.SaveChangesAsync();
        TempData["Success"] = "Production order resubmitted for QC inspection.";
        return RedirectToPage(new { id });
    }

    // ── Mark Complete ─────────────────────────────────────────
    public async Task<IActionResult> OnPostCompleteAsync(Guid id)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        try { po.Complete(currentUser.UserId); }
        catch (Exception ex) { TempData["Error"] = ex.Message; return RedirectToPage(new { id }); }
        await productionRepo.SaveAsync(po);
        TempData["Success"] = "Production order completed.";
        return RedirectToPage(new { id });
    }

    // ── Cancel ────────────────────────────────────────────────
    public async Task<IActionResult> OnPostCancelAsync(Guid id, string reason)
    {
        var result = await mediator.Send(new CancelProductionOrderCommand(id, reason));
        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess ? "Production order cancelled." : result.Error;
        return RedirectToPage(new { id });
    }

    // ── Complete Stage + capture all production details ───────────
    public async Task<IActionResult> OnPostCompleteWithDetailsAsync(
        Guid productionOrderId, Guid jobCardId,
        int qcOkQuantity, decimal qcOkWeightGrams,
        int qcRejectQuantity, decimal qcRejectWeightGrams,
        string? workerName, string? department, DateOnly? receivedDate,
        int issueQuantity, decimal issueWeightGrams,
        int findingQuantity, decimal findingWeightGrams,
        int stoneQuantity, decimal stoneWeightCarats,
        decimal scrapWeightGrams, decimal dustWeightGrams, decimal lossWeightGrams,
        string? comment)
    {
        var po = await productionRepo.GetWithJobCardsAsync(productionOrderId, currentUser.TenantId);
        if (po is null) return NotFound();
        var jc = po.JobCards.FirstOrDefault(j => j.Id == jobCardId);
        if (jc is null) { TempData["Error"] = "Job card not found."; return RedirectToPage(new { id = productionOrderId }); }
        try
        {
            po.CompleteJobCard(jobCardId, qcOkQuantity, qcRejectQuantity, 0, 0, 0, currentUser.UserId);
            jc = po.JobCards.First(j => j.Id == jobCardId);
            jc.SetProductionDetails(department, receivedDate, issueQuantity, issueWeightGrams,
                findingQuantity, findingWeightGrams, stoneQuantity, stoneWeightCarats,
                qcOkWeightGrams, qcRejectWeightGrams, scrapWeightGrams, dustWeightGrams, lossWeightGrams);
            jc.SetWorkerComment(workerName, comment);
            await productionRepo.SaveAsync(po);
            TempData["Success"] = $"Stage '{jc.StageName}' completed.";
        }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { id = productionOrderId });
    }

    // ── Save Worker Name & Comment per Job Card ───────────────────
    public async Task<IActionResult> OnPostSaveJobCardWorkerAsync(Guid productionOrderId, Guid jobCardId, string? workerName, string? comment)
    {
        var po = await productionRepo.GetWithJobCardsAsync(productionOrderId, currentUser.TenantId);
        if (po is null) return NotFound();
        var jc = po.JobCards.FirstOrDefault(j => j.Id == jobCardId);
        if (jc is null) { TempData["Error"] = "Job card not found."; return RedirectToPage(new { id = productionOrderId }); }
        jc.SetWorkerComment(workerName, comment);
        await productionRepo.SaveAsync(po);
        TempData["Success"] = $"Stage '{jc.StageName}' updated.";
        return RedirectToPage(new { id = productionOrderId });
    }

    // ── Generate Job Cards (recovery: when seeded without domain) ─
    public async Task<IActionResult> OnPostGenerateJobCardsAsync(Guid id)
    {
        var po = await productionRepo.GetWithJobCardsAsync(id, currentUser.TenantId);
        if (po is null) return NotFound();
        if (po.JobCards.Any())
        {
            TempData["Error"] = "Job cards already exist for this order.";
            return RedirectToPage(new { id });
        }

        var routing = await db.RoutingTemplates
            .Include(r => r.Stages)
            .FirstOrDefaultAsync(r => r.Id == po.RoutingId && !r.IsDeleted);

        if (routing is null || !routing.Stages.Any())
        {
            TempData["Error"] = "Assigned routing template has no stages. Add stages to the routing first.";
            return RedirectToPage(new { id });
        }

        var stages = routing.Stages.Select(s =>
            (s.Id, s.StageName, s.Sequence, s.StandardTimeMinutes, s.IsQCCheckpoint, s.IsMandatory));
        po.GenerateJobCards(stages, currentUser.UserId);
        await productionRepo.SaveAsync(po);
        TempData["Success"] = $"{routing.Stages.Count} job cards generated from routing '{routing.RoutingName}'.";
        return RedirectToPage(new { id });
    }

    // ── Private helpers ───────────────────────────────────────
    private void LoadModel(ProductionOrder po)
    {
        var totalStages = po.JobCards.Count(jc => jc.IsMandatory);
        var done = po.JobCards.Count(jc => jc.IsMandatory && jc.Status == JobCardStatus.Completed);

        Order = new ProductionOrderDto(po.Id, po.PONumber, po.SalesOrderId, po.DesignId,
            po.Quantity, po.OutputQuantity, po.RejectQuantity, po.Priority, po.Status.ToString(),
            po.TargetStartDate, po.TargetEndDate, po.ActualStartDate, po.ActualEndDate,
            po.EstimatedCost, po.ActualCostToDate, totalStages, done,
            totalStages == 0 ? 0 : Math.Round((decimal)done / totalStages * 100, 1), po.CreatedAt);

        JobCards = po.JobCards.Select(jc => new JobCardDto(
            jc.Id, jc.ProductionOrderId, jc.StageName, jc.Sequence,
            jc.WorkstationId, jc.MachineId, jc.Status.ToString(),
            jc.ActualStart, jc.ActualEnd, jc.InputQuantity, jc.OutputQuantity,
            jc.ReworkQuantity, jc.RejectQuantity, jc.MetalIssuedGrams, jc.MetalReturnedGrams,
            jc.StandardTimeMinutes, jc.ActualTimeMinutes, jc.ProductivityRatio,
            jc.IsQCCheckpoint, jc.QCCheckpointPassed,
            jc.Employees.Select(e => new AssignedEmployeeDto(e.EmployeeId, e.IsPrimary)).ToList(),
            jc.WorkerName, jc.Notes, jc.Department, jc.ReceivedDate,
            jc.IssueQuantity, jc.IssueWeightGrams, jc.FindingQuantity, jc.FindingWeightGrams,
            jc.StoneQuantity, jc.StoneWeightCarats, jc.QCOkWeightGrams, jc.QCRejectWeightGrams,
            jc.ScrapWeightGrams, jc.DustWeightGrams, jc.LossWeightGrams
        )).ToList();

        // Decode DvnOrderId from SalesOrderId Guid (first 4 bytes = int)
        try
        {
            var bytes = po.SalesOrderId.ToByteArray();
            DvnOrderId = BitConverter.ToInt32(bytes, 0);
        }
        catch { DvnOrderId = 0; }
    }
}
