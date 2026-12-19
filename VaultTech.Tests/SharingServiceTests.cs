using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Permissions;
using VaultTech.Business.Sharing;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class SharingServiceTests
{
    private const int OwnerId = 2, OtherId = 3, ThirdId = 4, FolderId = 100, FileId = 10;

    private readonly FakeUnitOfWork _uow = new();
    private readonly RecordingPublisher _events = new();
    private readonly SharingService _service;

    public SharingServiceTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.UserRepo.Items.Add(new User { Id = OwnerId, UserName = "sahip", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = OtherId, UserName = "ayse", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = ThirdId, UserName = "ali", RoleId = 2 });
        _uow.FolderRepo.Items.Add(new Folder { Id = FolderId, Name = "Dosyalarım", OwnerId = OwnerId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = FileId, FileName = "rapor.pdf", FolderId = FolderId, OwnerId = OwnerId });
        _service = new SharingService(_uow, new PermissionService(_uow), _events);
    }

    private static ShareTarget File => new(ShareTargetType.File, FileId);
    private static ShareTarget Folder => new(ShareTargetType.Folder, FolderId);

    [Fact]
    public async Task KullaniciAdiylaIzinVerilir_VeOlayYayinlanir()
    {
        await _service.GrantAsync(OwnerId, File, "ayse", FileAction.Read);

        var details = await _service.GetShareDetailsAsync(OwnerId, File);
        var entry = Assert.Single(details.Entries);
        Assert.Equal("ayse", entry.UserName);
        Assert.Equal(FileAction.Read, entry.Actions);

        var e = Assert.Single(_events.Received);
        Assert.Equal(VaultEventActions.PermissionGrant, e.Action);
        Assert.True(e.Success);
    }

    [Fact]
    public async Task OlmayanKullanici_HataVerir()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.GrantAsync(OwnerId, File, "yok", FileAction.Read));
    }

    [Fact]
    public async Task SahibeIzinVerilmez()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.GrantAsync(OwnerId, File, "sahip", FileAction.Read));
    }

    [Fact]
    public async Task YetkisizPaylasma_ReddedilirVeKayitaGecer()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.GrantAsync(OtherId, File, "ali", FileAction.Read));

        var e = Assert.Single(_events.Received);
        Assert.False(e.Success);
        Assert.Equal(OtherId, e.UserId);
    }

    [Fact]
    public async Task YetkisizKisi_IzinListesiniGoremez()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.GetShareDetailsAsync(OtherId, File));
    }

    [Fact]
    public async Task GeriAlma_ListedenKaldirirVeOlayYayinlar()
    {
        await _service.GrantAsync(OwnerId, Folder, "ayse", FileAction.Read);
        await _service.RevokeAsync(OwnerId, Folder, OtherId);

        Assert.Empty((await _service.GetShareDetailsAsync(OwnerId, Folder)).Entries);
        Assert.Equal(VaultEventActions.PermissionRevoke, _events.Received[^1].Action);
    }

    [Fact]
    public async Task BenimlePaylasilanlar_PaylasilanDosyaVeKlasoruListeler()
    {
        await _service.GrantAsync(OwnerId, Folder, "ayse", FileAction.Read);
        await _service.GrantAsync(OwnerId, File, "ayse", FileAction.Write);

        var items = await _service.GetSharedWithMeAsync(OtherId);

        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.Equal("sahip", i.OwnerName));
        Assert.Contains(items, i => i.Type == ShareTargetType.Folder && i.Name == "Dosyalarım");
        Assert.Contains(items, i => i.Type == ShareTargetType.File && i.Actions == FileAction.Write);
        Assert.Empty(await _service.GetSharedWithMeAsync(ThirdId));
    }

    private sealed class RecordingPublisher : IEventPublisher
    {
        public List<VaultEvent> Received { get; } = new();
        public Task PublishAsync(VaultEvent e) { Received.Add(e); return Task.CompletedTask; }
    }
}
