namespace VaultTech.Entities;

public class VaultFile
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredPath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int FolderId { get; set; }
    public Folder Folder { get; set; } = null!;
    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public int KeyRecordId { get; set; }
    public KeyRecord KeyRecord { get; set; } = null!;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
