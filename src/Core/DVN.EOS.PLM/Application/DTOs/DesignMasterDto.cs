namespace DVN.EOS.PLM.Application.DTOs;

public record DesignListDto(
    Guid Id,
    string SKUNumber,
    string CategoryName,
    string SubcategoryName,
    decimal WaxWeight,
    int Status,
    string StatusLabel,
    string? MainTextureName,
    string? Title,
    bool IsActiveForQuotation);

public record DesignDetailDto(
    Guid Id,
    string SKUNumber,
    int CategoryId,
    string CategoryName,
    int SubcategoryId,
    string SubcategoryName,
    decimal WaxWeight,
    string? MasterDyeNumber,
    int? MainTextureId,
    string? MainTextureName,
    int? SubTextureId,
    string? SubTextureName,
    int Status,
    string StatusLabel,
    string? Title,
    string? Description,
    string? Tags,
    List<DesignStoneDto> Stones,
    List<DesignMetalDto> Metals,
    List<DesignFindingDto> Findings,
    List<DesignImageDto> Images,
    DesignDimensionDto? Dimension);

public record DesignStoneDto(
    Guid Id,
    int StoneId,
    string StoneName,
    string ShapeName,
    string SizeName,
    string ColorName,
    string ClarityName,
    decimal Quantity,
    bool IsDefault,
    int Sequence);

public record DesignMetalDto(
    Guid Id,
    int MetalId,
    string MetalName,
    string KaratName,
    string ToneName,
    bool IsDefault,
    int Sequence);

public record DesignFindingDto(
    Guid Id,
    string FindingType,
    string? Description,
    decimal Quantity,
    string UOM,
    int Sequence);

public record DesignImageDto(
    Guid Id,
    string MediaType,
    string FileName,
    string? BlobUrl,
    bool IsMain,
    int Sequence);

public record DesignDimensionDto(
    Guid Id,
    string DimensionType,
    string? Size,
    decimal? Width,
    decimal? Height,
    decimal? Thickness,
    decimal? Length,
    decimal? InnerDiameter,
    decimal? OuterDiameter);
