using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Application;

public record DocumentUploadRequest(
    TenantId TenantId,
    string Title,
    string Category,
    string? SubCategory,
    string EntityType,
    Guid EntityId,
    string OriginalFileName,
    string ContentType,
    Stream Content,
    string Classification = "Internal",
    string? Tags = null);

public record DocumentRef(
    Guid DocumentId,
    string Title,
    string Category,
    string OriginalFileName,
    string BlobUri);

public interface IDocumentStore
{
    Task<DocumentRef> StoreAsync(DocumentUploadRequest request, CancellationToken ct = default);
    Task<string> GetSecureUrlAsync(Guid documentId, TenantId tenantId, int expiryMinutes = 60, CancellationToken ct = default);
    Task<Stream> DownloadAsync(Guid documentId, TenantId tenantId, CancellationToken ct = default);
}
