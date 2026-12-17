using VaultTech.Business.Events;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class EventObserverTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly ManualTimeProvider _time = new();

    private static VaultEvent Failed(int? userId = 5) => new()
    {
        UserId = userId,
        Action = VaultEventActions.FileDownload,
        TargetType = "File",
        TargetId = 10,
        Success = false,
        Details = "İzin reddedildi"
    };

    private EventPublisher CreatePublisher() => new(new IVaultEventObserver[]
    {
        new AuditLogObserver(_uow),
        new SecurityAlertObserver(new FailedAttemptTracker(_time), _uow)
    });

    [Fact]
    public async Task Yayinci_OlayiTumGozlemcilereIletir()
    {
        var first = new RecordingObserver();
        var second = new RecordingObserver();
        var publisher = new EventPublisher(new IVaultEventObserver[] { first, second });

        await publisher.PublishAsync(Failed());

        Assert.Single(first.Received);
        Assert.Single(second.Received);
    }

    [Fact]
    public async Task HataVerenGozlemci_DigerleriniDurdurmaz()
    {
        var after = new RecordingObserver();
        var publisher = new EventPublisher(new IVaultEventObserver[] { new ThrowingObserver(), after });

        await Assert.ThrowsAsync<AggregateException>(() => publisher.PublishAsync(Failed()));
        Assert.Single(after.Received);
    }

    [Fact]
    public async Task ReddedilenErisim_KayitaGecer()
    {
        await CreatePublisher().PublishAsync(Failed());

        var log = Assert.Single(_uow.AuditRepo.Items);
        Assert.Equal(VaultEventActions.FileDownload, log.Action);
        Assert.False(log.Success);
        Assert.Equal(5, log.UserId);
    }

    [Fact]
    public async Task UcBasarisizDeneme_GuvenlikUyarisiUretir()
    {
        var publisher = CreatePublisher();

        await publisher.PublishAsync(Failed());
        await publisher.PublishAsync(Failed());
        Assert.DoesNotContain(_uow.AuditRepo.Items, l => l.Action == VaultEventActions.SecurityAlert);

        await publisher.PublishAsync(Failed());
        Assert.Single(_uow.AuditRepo.Items, l => l.Action == VaultEventActions.SecurityAlert);
    }

    [Fact]
    public async Task PencereDisindakiDenemeler_Sayilmaz()
    {
        var publisher = CreatePublisher();

        await publisher.PublishAsync(Failed());
        await publisher.PublishAsync(Failed());
        _time.Advance(TimeSpan.FromMinutes(6));
        await publisher.PublishAsync(Failed());

        Assert.DoesNotContain(_uow.AuditRepo.Items, l => l.Action == VaultEventActions.SecurityAlert);
    }

    [Fact]
    public async Task BasariliOlay_UyariSayacinaEklenmez()
    {
        var publisher = CreatePublisher();
        var ok = Failed() with { Success = true };

        for (var i = 0; i < 5; i++)
            await publisher.PublishAsync(ok);

        Assert.DoesNotContain(_uow.AuditRepo.Items, l => l.Action == VaultEventActions.SecurityAlert);
    }

    private sealed class RecordingObserver : IVaultEventObserver
    {
        public List<VaultEvent> Received { get; } = new();
        public Task OnEventAsync(VaultEvent e) { Received.Add(e); return Task.CompletedTask; }
    }

    private sealed class ThrowingObserver : IVaultEventObserver
    {
        public Task OnEventAsync(VaultEvent e) => throw new InvalidOperationException("test");
    }

    /// <summary>Testte zamanı elle ilerletebilmek için.</summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
