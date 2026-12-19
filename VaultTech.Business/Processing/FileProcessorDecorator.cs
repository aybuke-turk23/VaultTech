namespace VaultTech.Business.Processing;

/// <summary>
/// Bütün dekoratörlerin temeli. Yüklemede önce kendi işini yapar, sonra içtekine verir;
/// indirmede önce içtekinin sonucunu alır, sonra kendi işini geri çevirir.
/// </summary>
public abstract class FileProcessorDecorator : IFileProcessor
{
    private readonly IFileProcessor _inner;

    protected FileProcessorDecorator(IFileProcessor inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public byte[] ProcessUpload(byte[] data, FileProcessingContext context) =>
        _inner.ProcessUpload(OnUpload(data, context), context);

    public byte[] ProcessDownload(byte[] data, FileProcessingContext context) =>
        OnDownload(_inner.ProcessDownload(data, context), context);

    protected abstract byte[] OnUpload(byte[] data, FileProcessingContext context);
    protected abstract byte[] OnDownload(byte[] data, FileProcessingContext context);
}
