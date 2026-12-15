namespace VaultTech.Entities;

public class Folder
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public Folder? Parent { get; set; }
    public List<Folder> Children { get; set; } = new();
    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public List<VaultFile> Files { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
