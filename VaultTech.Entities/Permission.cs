namespace VaultTech.Entities;

public class Permission
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int? VaultFileId { get; set; }
    public VaultFile? VaultFile { get; set; }
    public int? FolderId { get; set; }
    public Folder? Folder { get; set; }
    public bool CanRead { get; set; }
    public bool CanWrite { get; set; }
    public bool CanDelete { get; set; }
    public bool CanShare { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
}
