using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.PLM.Domain;

public enum DesignMediaType
{
    Image,
    Video
}

/// <summary>
/// An image or video asset attached to a DesignMaster.
/// </summary>
public class DesignImage : Entity<Guid>
{
    public Guid DesignId { get; internal set; }

    public DesignMediaType MediaType { get; internal set; }
    public string FileName { get; internal set; } = default!;
    public string? BlobUrl { get; internal set; }
    public bool IsMain { get; internal set; }
    public int Sequence { get; internal set; }

    public DateTimeOffset UploadedAt { get; internal set; }
    public Guid UploadedBy { get; internal set; }

    private DesignImage() { }

    public static DesignImage Create(
        Guid designId, DesignMediaType mediaType, string fileName,
        string? blobUrl, bool isMain, int sequence, Guid uploadedBy)
    {
        var img = new DesignImage();
        img.Id = Guid.NewGuid();
        img.DesignId = designId;
        img.MediaType = mediaType;
        img.FileName = fileName;
        img.BlobUrl = blobUrl;
        img.IsMain = isMain;
        img.Sequence = sequence;
        img.UploadedAt = DateTimeOffset.UtcNow;
        img.UploadedBy = uploadedBy;
        return img;
    }

    public void UnsetMain() => IsMain = false;
}

