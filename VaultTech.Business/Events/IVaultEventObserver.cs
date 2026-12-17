namespace VaultTech.Business.Events;

/// <summary>
/// Observer deseninde "gözlemci". Yeni bir tepki eklemek için (ör. e-posta uyarısı)
/// bu arayüzü uygulayan yeni bir sınıf yazıp Program.cs'e kaydetmek yeterlidir;
/// mevcut kod değişmez (açık/kapalı ilkesi).
/// </summary>
public interface IVaultEventObserver
{
    Task OnEventAsync(VaultEvent vaultEvent);
}
