namespace VaultTech.Business.Processing;

/// <summary>İşleme hattındaki adımların ihtiyaç duyduğu bilgiler.</summary>
public sealed class FileProcessingContext
{
    /// <summary>Dosyanın kendi anahtarı (şifreleme adımı için).</summary>
    public byte[]? Key { get; init; }

    /// <summary>Dosyanın IV'si (şifreleme adımı için).</summary>
    public byte[]? Iv { get; init; }

    public string ContentType { get; init; } = string.Empty;

    /// <summary>İndiren kullanıcının adı (filigran adımı için). Yüklemede boş kalır.</summary>
    public string? DownloadedBy { get; init; }

    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
}
