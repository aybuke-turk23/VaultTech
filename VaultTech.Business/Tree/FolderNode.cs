using VaultTech.Entities;

namespace VaultTech.Business.Tree;

/// <summary>
/// Composite deseninde bileşik öğe: alt klasörleri ve dosyaları olan klasör.
/// Boyut ve dosya sayısı çocuklardan toplanır; çocuk klasörse o da kendi çocuklarından toplar.
/// </summary>
public class FolderNode : IVaultItem
{
    private readonly List<IVaultItem> _children = new();

    public FolderNode(Folder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        Id = folder.Id;
        ParentId = folder.ParentId;
        Name = folder.Name;
        OwnerId = folder.OwnerId;
        CreatedAt = folder.CreatedAt;
    }

    public int Id { get; }
    public int? ParentId { get; }
    public string Name { get; }
    public int OwnerId { get; }
    public bool IsFolder => true;
    public DateTime CreatedAt { get; }

    /// <summary>Önce alt klasörler, sonra dosyalar; ikisi de ada göre sıralı.</summary>
    public IReadOnlyList<IVaultItem> Children => _children;

    public long SizeBytes => _children.Sum(c => c.SizeBytes);
    public int FileCount => _children.Sum(c => c.FileCount);

    public void Add(IVaultItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (ReferenceEquals(item, this))
            throw new ArgumentException("Klasör kendi içine eklenemez.", nameof(item));
        _children.Add(item);
    }
}
