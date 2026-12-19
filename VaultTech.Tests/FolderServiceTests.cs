using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Folders;
using VaultTech.Business.Permissions;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class FolderServiceTests
{
    private const int OwnerId = 2, OtherId = 3, AdminId = 1;
    private const int RootId = 100, OdevlerId = 101, NotlarId = 102;

    private readonly FakeUnitOfWork _uow = new();
    private readonly RecordingPublisher _events = new();
    private readonly FolderService _service;

    public FolderServiceTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 1, Name = RoleNames.Admin });
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.UserRepo.Items.Add(new User { Id = AdminId, UserName = "admin", RoleId = 1 });
        _uow.UserRepo.Items.Add(new User { Id = OwnerId, UserName = "sahip", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = OtherId, UserName = "ayse", RoleId = 2 });
        _uow.FolderRepo.Items.Add(new Folder { Id = RootId, Name = FolderNames.Root, OwnerId = OwnerId });
        _uow.FolderRepo.Items.Add(new Folder { Id = OdevlerId, Name = "Ödevler", ParentId = RootId, OwnerId = OwnerId });
        _uow.FolderRepo.Items.Add(new Folder { Id = NotlarId, Name = "Notlar", ParentId = OdevlerId, OwnerId = OwnerId });
        _service = new FolderService(_uow, new PermissionService(_uow), _events);
    }

    private Folder Find(int id) => _uow.FolderRepo.Items.Single(f => f.Id == id);

    // --- Oluşturma ---

    [Fact]
    public async Task Sahip_KlasorOlusturur_VeOlayYayinlanir()
    {
        var result = await _service.CreateAsync(OwnerId, RootId, "  Projeler  ");

        Assert.Equal(FolderOperationStatus.Success, result.Status);
        var created = Assert.Single(_uow.FolderRepo.Items, f => f.Name == "Projeler");
        Assert.Equal(RootId, created.ParentId);
        Assert.Equal(OwnerId, created.OwnerId);

        var e = Assert.Single(_events.Received);
        Assert.Equal(VaultEventActions.FolderCreate, e.Action);
        Assert.Equal("Folder", e.TargetType);
        Assert.True(e.Success);
    }

    [Theory]
    [InlineData("ödevler")]
    [InlineData("ÖDEVLER")]
    public async Task AyniAdliKardesKlasor_Olusturulamaz(string name)
    {
        var result = await _service.CreateAsync(OwnerId, RootId, name);

        Assert.Equal(FolderOperationStatus.NameTaken, result.Status);
        Assert.Equal(3, _uow.FolderRepo.Items.Count);
    }

    [Fact]
    public async Task AyniAd_FarkliUstKlasordeOlabilir()
    {
        var result = await _service.CreateAsync(OwnerId, OdevlerId, "Ödevler");
        Assert.Equal(FolderOperationStatus.Success, result.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("..")]
    [InlineData("soru?")]
    public async Task GecersizAd_Reddedilir(string name)
    {
        var result = await _service.CreateAsync(OwnerId, RootId, name);
        Assert.Equal(FolderOperationStatus.InvalidName, result.Status);
    }

    [Fact]
    public async Task CokUzunAd_Reddedilir()
    {
        var result = await _service.CreateAsync(OwnerId, RootId, new string('a', FolderService.MaxNameLength + 1));
        Assert.Equal(FolderOperationStatus.InvalidName, result.Status);
    }

    [Fact]
    public async Task IzniOlmayan_KlasorOlusturamaz_VeReddedilenOlayYayinlanir()
    {
        var result = await _service.CreateAsync(OtherId, RootId, "Gizli");

        Assert.Equal(FolderOperationStatus.NotAuthorized, result.Status);
        Assert.Equal(3, _uow.FolderRepo.Items.Count);
        var e = Assert.Single(_events.Received);
        Assert.Equal(VaultEventActions.FolderCreate, e.Action);
        Assert.False(e.Success);
    }

    [Fact]
    public async Task YazmaIzniOlan_PaylasilanKlasoreEkler_SahibiKlasorSahibiOlur()
    {
        _uow.PermissionRepo.Items.Add(new Permission { Id = 1, UserId = OtherId, FolderId = OdevlerId, CanRead = true, CanWrite = true });

        var result = await _service.CreateAsync(OtherId, OdevlerId, "Ayşe'nin notları");

        Assert.Equal(FolderOperationStatus.Success, result.Status);
        var created = Assert.Single(_uow.FolderRepo.Items, f => f.Name == "Ayşe'nin notları");
        Assert.Equal(OwnerId, created.OwnerId);
    }

    [Fact]
    public async Task YalnizcaOkumaIzniOlan_KlasorOlusturamaz()
    {
        _uow.PermissionRepo.Items.Add(new Permission { Id = 1, UserId = OtherId, FolderId = OdevlerId, CanRead = true });

        var result = await _service.CreateAsync(OtherId, OdevlerId, "Deneme");
        Assert.Equal(FolderOperationStatus.NotAuthorized, result.Status);
    }

    [Fact]
    public async Task OlmayanUstKlasor_NotFoundDoner()
    {
        var result = await _service.CreateAsync(OwnerId, 999, "Yeni");
        Assert.Equal(FolderOperationStatus.NotFound, result.Status);
    }

    // --- Yeniden adlandırma ---

    [Fact]
    public async Task Sahip_KlasoruYenidenAdlandirir()
    {
        var result = await _service.RenameAsync(OwnerId, NotlarId, "Ders notları");

        Assert.Equal(FolderOperationStatus.Success, result.Status);
        Assert.Equal("Ders notları", Find(NotlarId).Name);
        var e = Assert.Single(_events.Received);
        Assert.Equal(VaultEventActions.FolderRename, e.Action);
        Assert.Contains("Notlar -> Ders notları", e.Details);
    }

    [Fact]
    public async Task YalnizcaHarfBuyuklugunuDegistirmek_Olur()
    {
        var result = await _service.RenameAsync(OwnerId, NotlarId, "NOTLAR");

        Assert.Equal(FolderOperationStatus.Success, result.Status);
        Assert.Equal("NOTLAR", Find(NotlarId).Name);
    }

    [Fact]
    public async Task KardesKlasorunAdi_Verilemez()
    {
        _uow.FolderRepo.Items.Add(new Folder { Id = 103, Name = "Sınavlar", ParentId = OdevlerId, OwnerId = OwnerId });

        var result = await _service.RenameAsync(OwnerId, NotlarId, "sınavlar");

        Assert.Equal(FolderOperationStatus.NameTaken, result.Status);
        Assert.Equal("Notlar", Find(NotlarId).Name);
    }

    [Fact]
    public async Task KokKlasorunAdi_Degistirilemez()
    {
        var result = await _service.RenameAsync(OwnerId, RootId, "Başka");

        Assert.Equal(FolderOperationStatus.CannotModifyRoot, result.Status);
        Assert.Equal(FolderNames.Root, Find(RootId).Name);
    }

    [Fact]
    public async Task IzniOlmayan_YenidenAdlandiramaz()
    {
        var result = await _service.RenameAsync(OtherId, NotlarId, "Benim");

        Assert.Equal(FolderOperationStatus.NotAuthorized, result.Status);
        Assert.Equal("Notlar", Find(NotlarId).Name);
        Assert.False(Assert.Single(_events.Received).Success);
    }

    // --- Silme ---

    [Fact]
    public async Task BosKlasor_Silinir_VeOlayYayinlanir()
    {
        var result = await _service.DeleteAsync(OwnerId, NotlarId);

        Assert.Equal(FolderOperationStatus.Success, result.Status);
        Assert.DoesNotContain(_uow.FolderRepo.Items, f => f.Id == NotlarId);
        var e = Assert.Single(_events.Received);
        Assert.Equal(VaultEventActions.FolderDelete, e.Action);
        Assert.Equal(NotlarId, e.TargetId);
    }

    [Fact]
    public async Task AltKlasoruOlanKlasor_Silinmez()
    {
        var result = await _service.DeleteAsync(OwnerId, OdevlerId);

        Assert.Equal(FolderOperationStatus.NotEmpty, result.Status);
        Assert.Contains(_uow.FolderRepo.Items, f => f.Id == OdevlerId);
    }

    [Fact]
    public async Task DosyasiOlanKlasor_Silinmez()
    {
        _uow.FileRepo.Items.Add(new VaultFile { Id = 10, FileName = "rapor.pdf", FolderId = NotlarId, OwnerId = OwnerId });

        var result = await _service.DeleteAsync(OwnerId, NotlarId);
        Assert.Equal(FolderOperationStatus.NotEmpty, result.Status);
    }

    [Fact]
    public async Task KokKlasor_Silinmez()
    {
        _uow.FolderRepo.Items.RemoveAll(f => f.Id != RootId);

        var result = await _service.DeleteAsync(OwnerId, RootId);
        Assert.Equal(FolderOperationStatus.CannotModifyRoot, result.Status);
    }

    [Fact]
    public async Task SilmeIzniOlmayan_Silemez()
    {
        _uow.PermissionRepo.Items.Add(new Permission { Id = 1, UserId = OtherId, FolderId = NotlarId, CanRead = true, CanWrite = true });

        var result = await _service.DeleteAsync(OtherId, NotlarId);

        Assert.Equal(FolderOperationStatus.NotAuthorized, result.Status);
        Assert.Contains(_uow.FolderRepo.Items, f => f.Id == NotlarId);
    }

    [Fact]
    public async Task Admin_BaskasininKlasorunuSilebilir()
    {
        var result = await _service.DeleteAsync(AdminId, NotlarId);
        Assert.Equal(FolderOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task OlmayanKlasor_NotFoundDoner()
    {
        Assert.Equal(FolderOperationStatus.NotFound, (await _service.DeleteAsync(OwnerId, 999)).Status);
        Assert.Equal(FolderOperationStatus.NotFound, (await _service.RenameAsync(OwnerId, 999, "x")).Status);
    }

    private sealed class RecordingPublisher : IEventPublisher
    {
        public List<VaultEvent> Received { get; } = new();
        public Task PublishAsync(VaultEvent e) { Received.Add(e); return Task.CompletedTask; }
    }
}
