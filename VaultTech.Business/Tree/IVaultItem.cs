namespace VaultTech.Business.Tree;

/// <summary>
/// Composite deseni: klasör ve dosyanın ortak arayüzü.
/// Sayfa, bir öğenin klasör mü dosya mı olduğunu bilmeden boyutunu ve dosya sayısını sorabilir.
/// </summary>
public interface IVaultItem
{
    /// <summary>Klasör ya da dosya Id'si. Bir klasörle bir dosyanın Id'si aynı olabilir; IsFolder'a da bakın.</summary>
    int Id { get; }

    /// <summary>Klasörde üst klasörün Id'si, dosyada içinde bulunduğu klasörün Id'si. Kök klasörde null.</summary>
    int? ParentId { get; }

    string Name { get; }
    int OwnerId { get; }
    bool IsFolder { get; }

    /// <summary>Dosyada kendi boyutu, klasörde içindeki her şeyin toplamı (bayt).</summary>
    long SizeBytes { get; }

    /// <summary>Dosyada 1, klasörde içindeki (alt klasörler dahil) dosya sayısı.</summary>
    int FileCount { get; }
}
