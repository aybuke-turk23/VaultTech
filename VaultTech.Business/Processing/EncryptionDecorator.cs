using VaultTech.Business.Security;

namespace VaultTech.Business.Processing;

/// <summary>
/// Şifreleme adımı. Algoritmayı kendisi bilmez, Strategy'ye (IEncryptionStrategy) bırakır.
/// </summary>
public sealed class EncryptionDecorator : FileProcessorDecorator
{
    private readonly IEncryptionStrategy _strategy;

    public EncryptionDecorator(IFileProcessor inner, IEncryptionStrategy strategy) : base(inner)
    {
        _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
    }

    protected override byte[] OnUpload(byte[] data, FileProcessingContext context) =>
        _strategy.Encrypt(data, RequireKey(context), RequireIv(context));

    protected override byte[] OnDownload(byte[] data, FileProcessingContext context) =>
        _strategy.Decrypt(data, RequireKey(context), RequireIv(context));

    private static byte[] RequireKey(FileProcessingContext c) =>
        c.Key ?? throw new InvalidOperationException("Şifreleme için anahtar verilmedi.");

    private static byte[] RequireIv(FileProcessingContext c) =>
        c.Iv ?? throw new InvalidOperationException("Şifreleme için IV verilmedi.");
}
