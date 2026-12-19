namespace VaultTech.Business.Processing;

/// <summary>Hattın en içteki halkası: veriye dokunmaz.</summary>
public sealed class PassThroughProcessor : IFileProcessor
{
    public byte[] ProcessUpload(byte[] data, FileProcessingContext context) => data;
    public byte[] ProcessDownload(byte[] data, FileProcessingContext context) => data;
}
