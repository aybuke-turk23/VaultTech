namespace VaultTech.Business.Events;

/// <summary>
/// Observer deseninde "yayıncı". Olayı üreten kod (AuthService, Proxy) yalnızca bu arayüzü bilir;
/// olayı kimlerin dinlediğini bilmez.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(VaultEvent vaultEvent);
}
