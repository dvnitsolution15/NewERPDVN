using DVN.EOS.PLM.Application.DTOs;
using DVN.EOS.PLM.Domain;

namespace DVN.EOS.PLM.Application;

public interface IDesignMasterRepository
{
    Task<DesignMaster?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken ct = default);
    Task<DesignMaster?> GetBySKUAsync(string sku, Guid tenantId, CancellationToken ct = default);
    Task<(List<DesignListDto> Items, int Total)> GetPagedAsync(
        Guid tenantId, int page, int pageSize,
        string? search, int? categoryId, int? status,
        CancellationToken ct = default);

    // Design-level save (create / update status / edit basic info)
    Task SaveAsync(DesignMaster design, CancellationToken ct = default);
    Task<string> GenerateNextSKUAsync(Guid tenantId, string? categoryName = null, string? subcategoryName = null, CancellationToken ct = default);

    // Child entity operations — direct DbSet inserts, no aggregate tracking issues
    Task<DesignStone>   AddStoneAsync   (DesignStone stone,     CancellationToken ct = default);
    Task<DesignMetal>   AddMetalAsync   (DesignMetal metal,     CancellationToken ct = default);
    Task<DesignFinding> AddFindingAsync (DesignFinding finding, CancellationToken ct = default);
    Task<DesignImage>   AddImageAsync   (DesignImage image,     CancellationToken ct = default);
    Task                SetDimensionAsync(DesignDimension dim,  CancellationToken ct = default);

    Task RemoveStoneAsync  (Guid stoneId,   Guid tenantId, CancellationToken ct = default);
    Task RemoveMetalAsync  (Guid metalId,   Guid tenantId, CancellationToken ct = default);
    Task RemoveFindingAsync(Guid findingId, Guid tenantId, CancellationToken ct = default);
    Task RemoveImageAsync  (Guid imageId,   Guid tenantId, CancellationToken ct = default);
}
