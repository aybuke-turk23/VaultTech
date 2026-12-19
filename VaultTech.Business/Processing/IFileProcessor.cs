namespace VaultTech.Business.Processing;

/// <summary>
/// Decorator deseni: dosya işleme hattının ortak arayüzü.
/// Her adım (sıkıştırma, şifreleme, filigran) bu arayüzü uygular ve bir sonrakini sarar.
/// Yüklemede dıştan içe, indirmede içten dışa çalışır; böylece indirme, yüklemenin tam tersidir.
/// </summary>
public interface IFileProcessor
{
    /// <summary>Diske yazmadan önce veriyi işler.</summary>
    byte[] ProcessUpload(byte[] data, FileProcessingContext context);

    /// <summary>Diskten okunan veriyi geri çevirir.</summary>
    byte[] ProcessDownload(byte[] data, FileProcessingContext context);
}
