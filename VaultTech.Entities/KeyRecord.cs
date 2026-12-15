namespace VaultTech.Entities;

public class KeyRecord
{
    public int Id { get; set; }
    public string Algorithm { get; set; } = string.Empty; // ör. "AES-256"
    public string EncryptedKey { get; set; } = string.Empty;
    public string IV { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
