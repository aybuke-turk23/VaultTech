using System.IO.Compression;
using VaultTech.Business.Files;

namespace VaultTech.Business.Processing;

/// <summary>Yüklemede GZip ile sıkıştırır, indirmede açar.</summary>
public sealed class CompressionDecorator : FileProcessorDecorator
{
    public CompressionDecorator(IFileProcessor inner) : base(inner) { }

    protected override byte[] OnUpload(byte[] data, FileProcessingContext context)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
            gzip.Write(data);
        return output.ToArray();
    }

    protected override byte[] OnDownload(byte[] data, FileProcessingContext context)
    {
        using var input = new MemoryStream(data);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();

        var buffer = new byte[81920];
        int read;
        while ((read = gzip.Read(buffer)) > 0)
        {
            if (output.Length + read > VaultFileLimits.MaxFileSizeBytes)
                throw new InvalidDataException("Açılan dosya izin verilen boyutu aşıyor.");
            output.Write(buffer, 0, read);
        }
        return output.ToArray();
    }
}
