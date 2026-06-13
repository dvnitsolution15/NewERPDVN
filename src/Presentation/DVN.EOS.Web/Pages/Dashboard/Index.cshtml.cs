using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Dashboard;

[Authorize]
public class IndexModel(
    IProductionOrderRepository productionRepo,
    IMetalLedgerRepository metalRepo,
    ICurrentUserService currentUser,
    EosDbContext db) : PageModel
{
    // KPIs
    public int TodaysOrderCount { get; private set; }
    public decimal TodaysOrderValue { get; private set; }
    public decimal MTDRevenue { get; private set; }
    public int MTDOrderCount { get; private set; }
    public int ActiveInquiryCount { get; private set; }
    public decimal ActiveProductionOrders { get; private set; }
    public int DelayedOrders { get; private set; }
    public decimal MetalInProduction { get; private set; }
    public decimal MetalLossToday { get; private set; }
    public decimal AROverdue { get; private set; }
    public int AROverdueCount { get; private set; }
    public int OpenComplaints { get; private set; }
    public int OverdueComplaints { get; private set; }
    public int ShipmentsInTransit { get; private set; }
    public decimal QCRejectionRatePct { get; private set; }
    public string CurrencyCode { get; private set; } = "USD";
    public int PendingQuotations { get; private set; }
    public int OpenPIs { get; private set; }

    // Collections
    public IReadOnlyList<ProductionBoardItemDto> ProductionBoardItems { get; private set; } = Array.Empty<ProductionBoardItemDto>();
    public List<MetalBalanceDto> MetalBalances { get; private set; } = new();
    public List<string> CriticalAlerts { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;
        var tenantGuid = tenantId.Value;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        // Load production board
        ProductionBoardItems = await productionRepo.GetBoardAsync(tenantId);

        // Load metal balances
        MetalBalances = await metalRepo.GetAllBalancesAsync(tenantId);

        // Production stats
        var boardItems = ProductionBoardItems;
        var activeCount = boardItems.Count;
        ActiveProductionOrders = activeCount;
        DelayedOrders = boardItems.Count(o => o.DaysOverdue.HasValue && o.DaysOverdue > 0);

        var goldBalance = MetalBalances.FirstOrDefault(b => b.MetalType == "Gold" && b.Karat == 750);
        MetalInProduction = goldBalance?.ClosingPureWeightGrams ?? 0;

        // DVN Sales KPIs from Phase 4 tables
        var ordersToday = await db.DvnOrders
            .Where(o => o.TenantId == tenantGuid && o.OrderDate == today)
            .ToListAsync();
        TodaysOrderCount = ordersToday.Count;
        TodaysOrderValue = ordersToday.Sum(o => o.TotalValueUSD);

        var ordersMTD = await db.DvnOrders
            .Where(o => o.TenantId == tenantGuid && o.OrderDate >= monthStart && o.OrderDate <= today)
            .ToListAsync();
        MTDOrderCount = ordersMTD.Count;
        MTDRevenue = ordersMTD.Sum(o => o.TotalValueUSD);

        ActiveInquiryCount = await db.SalesInquiries
            .CountAsync(i => i.TenantId == tenantGuid && i.Status == "New");

        PendingQuotations = await db.SalesQuotations
            .CountAsync(q => q.TenantId == tenantGuid && (q.Status == "Draft" || q.Status == "Sent"));

        OpenPIs = await db.SalesProformaInvoices
            .CountAsync(p => p.TenantId == tenantGuid && p.Status == "Draft");

        // Alerts
        if (DelayedOrders > 0)
            CriticalAlerts.Add($"{DelayedOrders} production order(s) are past their target delivery date.");

        foreach (var balance in MetalBalances.Where(b => b.ClosingPureWeightGrams < 0))
            CriticalAlerts.Add($"NEGATIVE METAL BALANCE: {balance.KaratLabel} = {balance.ClosingPureWeightGrams:F4}g");

        var overdueOrders = await db.DvnOrders
            .Where(o => o.TenantId == tenantGuid
                && o.Status != "Delivered" && o.Status != "Closed" && o.Status != "Cancelled"
                && o.ConfirmedDeliveryDate != null && o.ConfirmedDeliveryDate < today)
            .CountAsync();
        if (overdueOrders > 0)
            CriticalAlerts.Add($"{overdueOrders} DVN order(s) past confirmed delivery date.");

        // Stubs (future modules)
        AROverdue = 0; AROverdueCount = 0;
        OpenComplaints = 0; OverdueComplaints = 0;
        ShipmentsInTransit = 0; QCRejectionRatePct = 0;
        MetalLossToday = 0; CashBalance = 0;
    }

    public decimal CashBalance { get; private set; }

    public string FormatCurrency(decimal value)
    {
        var symbol = CurrencyCode switch
        {
            "INR" => "₹",
            "EUR" => "€",
            "GBP" => "£",
            "AED" => "AED ",
            _ => "$"
        };
        return $"{symbol}{value:N0}";
    }
}
