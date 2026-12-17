using VaultTech.Business;
using VaultTech.Business.Permissions;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class PermissionServiceTests
{
    // Kullanıcılar
    private const int AdminId = 1, OwnerId = 2, OtherId = 3;
    // Klasör ağacı: Kök(100) > Alt(101) > Dosya(10)
    private const int RootFolderId = 100, SubFolderId = 101, FileId = 10;

    private readonly FakeUnitOfWork _uow = new();
    private readonly PermissionService _service;

    public PermissionServiceTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 1, Name = RoleNames.Admin });
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.UserRepo.Items.Add(new User { Id = AdminId, UserName = "admin", RoleId = 1 });
        _uow.UserRepo.Items.Add(new User { Id = OwnerId, UserName = "sahip", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = OtherId, UserName = "diger", RoleId = 2 });
        _uow.FolderRepo.Items.Add(new Folder { Id = RootFolderId, Name = "Kök", OwnerId = OwnerId });
        _uow.FolderRepo.Items.Add(new Folder { Id = SubFolderId, Name = "Alt", ParentId = RootFolderId, OwnerId = OwnerId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = FileId, FileName = "rapor.pdf", FolderId = SubFolderId, OwnerId = OwnerId });
        _service = new PermissionService(_uow);
    }

    [Fact]
    public async Task IzinsizKullanici_Reddedilir()
    {
        Assert.False(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read));
        Assert.False(await _service.CanAccessFolderAsync(OtherId, RootFolderId, FileAction.Read));
    }

    [Fact]
    public async Task Admin_HerZamanGecer()
    {
        Assert.True(await _service.CanAccessFileAsync(AdminId, FileId, FileAction.All));
        Assert.True(await _service.CanAccessFolderAsync(AdminId, RootFolderId, FileAction.All));
    }

    [Fact]
    public async Task Sahip_KendiDosyasinaErisir()
    {
        Assert.True(await _service.CanAccessFileAsync(OwnerId, FileId, FileAction.All));
    }

    [Fact]
    public async Task VerilenIzin_SadeceOIslemeIzinVerir()
    {
        await _service.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Read);

        Assert.True(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read));
        Assert.False(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Delete));
    }

    [Fact]
    public async Task PaylasmaYetkisiOlmayan_IzinVeremez()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.GrantFileAccessAsync(OtherId, FileId, OtherId, FileAction.Read));
    }

    [Fact]
    public async Task GeriAlinanIzin_ArtikGecmez()
    {
        await _service.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Read);
        await _service.RevokeFileAccessAsync(OwnerId, FileId, OtherId);

        Assert.False(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read));
    }

    [Fact]
    public async Task OlmayanDosya_Reddedilir()
    {
        Assert.False(await _service.CanAccessFileAsync(OtherId, 999, FileAction.Read));
    }

    // --- Klasör mirası ---

    [Fact]
    public async Task KokKlasoreVerilenIzin_AltKlasoreVeDosyayaGecer()
    {
        await _service.GrantFolderAccessAsync(OwnerId, RootFolderId, OtherId, FileAction.Read);

        Assert.True(await _service.CanAccessFolderAsync(OtherId, SubFolderId, FileAction.Read));
        Assert.True(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read));
        Assert.False(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Write));
    }

    [Fact]
    public async Task AltKlasoreVerilenIzin_UsteGecmez()
    {
        await _service.GrantFolderAccessAsync(OwnerId, SubFolderId, OtherId, FileAction.Read);

        Assert.False(await _service.CanAccessFolderAsync(OtherId, RootFolderId, FileAction.Read));
    }

    [Fact]
    public async Task KlasorVeDosyaIzinleri_Birlesir()
    {
        await _service.GrantFolderAccessAsync(OwnerId, RootFolderId, OtherId, FileAction.Read);
        await _service.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Write);

        Assert.True(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read | FileAction.Write));
    }

    [Fact]
    public async Task KlasorSahibi_IcindekiBaskasininDosyasinaErisir()
    {
        _uow.FileRepo.Items.Add(new VaultFile { Id = 11, FileName = "misafir.txt", FolderId = SubFolderId, OwnerId = OtherId });

        Assert.True(await _service.CanAccessFileAsync(OwnerId, 11, FileAction.All));
    }

    [Fact]
    public async Task KlasorIzniGeriAlininca_DosyayaErisimBiter()
    {
        await _service.GrantFolderAccessAsync(OwnerId, RootFolderId, OtherId, FileAction.Read);
        await _service.RevokeFolderAccessAsync(OwnerId, RootFolderId, OtherId);

        Assert.False(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read));
    }
}
