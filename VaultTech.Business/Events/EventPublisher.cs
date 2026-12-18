namespace VaultTech.Business.Events;

/// <summary>
/// Olayı kayıtlı tüm gözlemcilere iletir. Gözlemci listesi dışarıdan (DI ile) verilir.
/// Bir gözlemci hata verse de diğerleri çalışır; hatalar en sonda birlikte fırlatılır.
/// </summary>
public class EventPublisher : IEventPublisher
{
    private readonly IReadOnlyList<IVaultEventObserver> _observers;

    public EventPublisher(IEnumerable<IVaultEventObserver> observers)
    {
        _observers = observers.ToList();
    }

    public async Task PublishAsync(VaultEvent vaultEvent)
    {
        ArgumentNullException.ThrowIfNull(vaultEvent);

        List<Exception>? errors = null;
        foreach (var observer in _observers)
        {
            try
            {
                await observer.OnEventAsync(vaultEvent);
            }
            catch (Exception ex)
            {
                (errors ??= new()).Add(ex);
            }
        }

        if (errors is not null)
            throw new AggregateException("Bazı gözlemciler olayı işleyemedi.", errors);
    }
}
