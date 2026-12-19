namespace VaultTech.Business.Files;

public static class VaultFileLimits
{
    /// <summary>
    /// En büyük dosya boyutu: 20 MB. Blazor'da OpenReadStream(maxAllowedSize: VaultFileLimits.MaxFileSizeBytes)
    /// olarak da verilmeli; yoksa varsayılan 512 KB'ta keser.
    /// </summary>
    public const long MaxFileSizeBytes = 20 * 1024 * 1024;
}
