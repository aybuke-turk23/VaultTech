using System.Text;

namespace VaultTech.Business.Processing;

/// <summary>
/// İndirmede metin dosyalarının sonuna "bu dosyayı X indirdi" satırı ekler.
/// Yüklemede bir şey yapmaz. Resim, PDF gibi ikili dosyalara dokunmaz; onları bozardı.
/// </summary>
public sealed class WatermarkDecorator : FileProcessorDecorator
{
    public WatermarkDecorator(IFileProcessor inner) : base(inner) { }

    protected override byte[] OnUpload(byte[] data, FileProcessingContext context) => data;

    protected override byte[] OnDownload(byte[] data, FileProcessingContext context)
    {
        if (string.IsNullOrWhiteSpace(context.DownloadedBy) ||
            !context.ContentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
            return data;

        var mark = $"{Environment.NewLine}--- Bu dosyayı {context.DownloadedBy} " +
                   $"{context.TimestampUtc:yyyy-MM-dd HH:mm} (UTC) tarihinde VaultTech'ten indirdi ---{Environment.NewLine}";
        return [.. data, .. Encoding.UTF8.GetBytes(mark)];
    }
}
