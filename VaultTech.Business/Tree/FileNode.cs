using VaultTech.Entities;

namespace VaultTech.Business.Tree;

/// <summary>Composite deseninde yaprak: içinde başka öğe olmayan dosya.</summary>
public class FileNode : IVaultItem
{
    public FileNode(VaultFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        Id = file.Id;
        ParentId = file.FolderId;
        Name = file.FileName;
        OwnerId = file.OwnerId;
        SizeBytes = file.SizeBytes;
        ContentType = file.ContentType;
        UploadedAt = file.UploadedAt;
    }

    public int Id { get; }
    public int? ParentId { get; }
    public string Name { get; }
    public int OwnerId { get; }
    public bool IsFolder => false;
    public long SizeBytes { get; }
    public int FileCount => 1;

    public string ContentType { get; }
    public DateTime UploadedAt { get; }
}
