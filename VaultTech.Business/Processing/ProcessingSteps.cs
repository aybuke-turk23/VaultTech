namespace VaultTech.Business.Processing;

[Flags]
public enum ProcessingSteps
{
    None = 0,
    Compression = 1,
    Encryption = 2,
    Watermark = 4,
    Standard = Compression | Encryption | Watermark
}
