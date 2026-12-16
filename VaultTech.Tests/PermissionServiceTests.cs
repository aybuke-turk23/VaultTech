using VaultTech.Business;
using VaultTech.Business.Permissions;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class PermissionServiceTests
{
    private const int AdminId = 1, OwnerId = 2, OtherId = 3, FileId = 10;

    private readonly FakeUnitOfWork _uow = new();
    private readonly PermissionService _service;

    public PermissionServiceTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 1, Name = RoleNames.Admin });
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.UserRepo.Items.Add(new User { Id = AdminId, UserName = "admin", RoleId = 1 });
        _uow.UserRepo.Items.Add(new User { Id = OwnerId, UserName = "sahip", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = OtherId, UserName = "diger", RoleId = 2 });
        _uow.FileRepo.Items.Add(new VaultFile { Id = FileId, FileName = "rapor.pdf", OwnerId = OwnerId });
        _service = new PermissionService(_uow);
    }

    [Fact]
    public async Task IzinsizKullanici_Reddedilir()
    {
        Assert.False(await _service.CanAccessFileAsync(OtherId, FileId, FileAction.Read));
    }

    [Fact]
    public async Task Admin_HerZamanGecer()
    {
        Assert.True(await _service.CanAccessFileAsync(AdminId, FileId, FileAction.All));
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
}
