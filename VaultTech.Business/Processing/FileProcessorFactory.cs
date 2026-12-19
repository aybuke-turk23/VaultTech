using VaultTech.Business.Security;

namespace VaultTech.Business.Processing;

public class FileProcessorFactory : IFileProcessorFactory
{
    private readonly IEncryptionStrategy _strategy;

    public FileProcessorFactory(IEncryptionStrategy strategy)
    {
        _strategy = strategy;
    }

    /// <summary>
    /// Zinciri içten dışa kurar. Standart zincir: Filigran(Sıkıştırma(Şifreleme(boş)))
    /// Yükleme: sıkıştır, sonra şifrele. İndirme: çöz, aç, sonra filigran ekle.
    /// </summary>
    public IFileProcessor Create(ProcessingSteps steps = ProcessingSteps.Standard)
    {
        IFileProcessor processor = new PassThroughProcessor();

        if (steps.HasFlag(ProcessingSteps.Encryption))
            processor = new EncryptionDecorator(processor, _strategy);
        if (steps.HasFlag(ProcessingSteps.Compression))
            processor = new CompressionDecorator(processor);
        if (steps.HasFlag(ProcessingSteps.Watermark))
            processor = new WatermarkDecorator(processor);

        return processor;
    }
}
