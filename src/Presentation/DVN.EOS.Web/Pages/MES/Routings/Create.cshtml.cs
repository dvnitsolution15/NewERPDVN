using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.Commands;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.MES.Routings;

[Authorize]
public class CreateModel(IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    [BindProperty] public string RoutingCode { get; set; } = "";
    [BindProperty] public string RoutingName { get; set; } = "";
    [BindProperty] public string ProductCategory { get; set; } = "";
    [BindProperty] public List<string> StageNames { get; set; } = new();
    [BindProperty] public List<string> StageCodes { get; set; } = new();
    [BindProperty] public List<string?> WorkCenterTypes { get; set; } = new();
    [BindProperty] public List<int> StandardTimes { get; set; } = new();
    [BindProperty] public List<int> IsQCCheckpoints { get; set; } = new();
    [BindProperty] public List<int> IsMandatories { get; set; } = new();

    public record DefaultStageInfo(string Name, string Code, string? WorkCenter, int StandardMins, bool IsQC, bool IsMandatory);

    public List<DefaultStageInfo> DefaultStages { get; } = new()
    {
        new("Casting", "CAST", "Casting", 120, false, true),
        new("Filing", "FILE", "Filing", 60, false, true),
        new("Assembly", "ASSY", "General", 45, false, true),
        new("Stone Setting", "SET", "Setting", 90, false, true),
        new("Polish", "POL", "Polish", 45, false, true),
        new("Plating", "PLAT", "Plating", 30, false, true),
        new("Final QC", "QC", "QC", 30, true, true),
        new("Packing", "PACK", "Packing", 20, false, true),
    };

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(RoutingCode) || string.IsNullOrWhiteSpace(RoutingName) || string.IsNullOrWhiteSpace(ProductCategory))
        {
            TempData["Error"] = "Code, Name and Category are required.";
            return Page();
        }

        var stages = new List<RoutingStageDefinition>();
        for (int i = 0; i < StageNames.Count; i++)
        {
            var name = StageNames.ElementAtOrDefault(i);
            if (string.IsNullOrWhiteSpace(name)) continue;
            var code = StageCodes.ElementAtOrDefault(i);
            if (string.IsNullOrWhiteSpace(code)) code = name.ToUpperInvariant().Replace(" ", "")[..Math.Min(6, name.Length)];

            stages.Add(new RoutingStageDefinition(
                Code: code,
                Name: name.Trim(),
                Sequence: stages.Count + 1,
                WorkCenter: WorkCenterTypes.ElementAtOrDefault(i),
                StandardMins: StandardTimes.ElementAtOrDefault(i) > 0 ? StandardTimes.ElementAtOrDefault(i) : 30,
                IsQCCheckpoint: IsQCCheckpoints.Contains(i + 1),
                IsMandatory: IsMandatories.Contains(i + 1)));
        }

        if (!stages.Any()) { TempData["Error"] = "At least one production stage is required."; return Page(); }

        var result = await mediator.Send(new CreateRoutingCommand(
            RoutingCode.Trim().ToUpperInvariant(), RoutingName.Trim(), ProductCategory, stages));

        if (result.IsSuccess)
        {
            TempData["Success"] = $"Routing '{RoutingName}' created with {stages.Count} stages.";
            return RedirectToPage("/MES/Routings/Index");
        }
        TempData["Error"] = result.Error;
        return Page();
    }
}