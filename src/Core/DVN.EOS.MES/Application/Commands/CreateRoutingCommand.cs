using DVN.EOS.MES.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;

namespace DVN.EOS.MES.Application.Commands;

public record CreateRoutingCommand(
    string RoutingCode,
    string RoutingName,
    string ProductCategory,
    IEnumerable<RoutingStageDefinition> Stages) : ICommand<RoutingResult>;

public record RoutingStageDefinition(string Code, string Name, int Sequence, string? WorkCenter, int StandardMins, bool IsQCCheckpoint, bool IsMandatory);

public record RoutingResult(Guid RoutingId, string RoutingCode, string RoutingName, int StageCount);

public class CreateRoutingCommandHandler(
    IRoutingRepository routingRepo,
    ICurrentUserService currentUser) : ICommandHandler<CreateRoutingCommand, RoutingResult>
{
    public async Task<Result<RoutingResult>> Handle(CreateRoutingCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.MES.RoutingsConfigure))
            return Result<RoutingResult>.Forbidden();

        var routing = RoutingTemplate.Create(
            currentUser.TenantId,
            cmd.RoutingCode,
            cmd.RoutingName,
            cmd.ProductCategory,
            currentUser.UserId);

        foreach (var stage in cmd.Stages.OrderBy(s => s.Sequence))
        {
            routing.AddStage(
                stage.Code,
                stage.Name,
                stage.Sequence,
                stage.WorkCenter,
                stage.StandardMins,
                stage.IsQCCheckpoint,
                stage.IsMandatory,
                false);
        }

        await routingRepo.SaveAsync(routing, ct);

        return Result<RoutingResult>.Success(
            new RoutingResult(routing.Id, routing.RoutingCode, routing.RoutingName, cmd.Stages.Count()));
    }
}
