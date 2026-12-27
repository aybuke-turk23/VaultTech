using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Permissions;
using VaultTech.Business.Sharing;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

/// <summary>Rol sınırı: Viewer başkalarının dosya ve klasörlerinde yalnızca okur; kendi dosyalarında sınır yoktur.</summary>
public class RoleLimitTests
{
    private const int OwnerId = 2, ViewerId = 3, FolderId = 100, SubFolderId = 101, FileId = 10;
    private const int ViewerRootId = 200, ViewerFileId = 20;

    private readonly FakeUnitOfWork _uow = new();
    private readonly PermissionService _permissions;

    public RoleLimitTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.RoleRepo.Items.Add(new Role { Id = 3, Name = RoleNames.Viewer });
        _uow.UserRepo.Items.Add(new User { Id = OwnerId, UserName = "sahip", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = ViewerId, UserName = "izleyici", RoleId = 3 });
        _uow.FolderRepo.Items.Add(new Folder { Id = FolderId, Name = "Dosyalarım", OwnerId = OwnerId });
        _uow.FolderRepo.Items.Add(new Folder { Id = SubFolderId, Name = "Alt", ParentId = FolderId, OwnerId = OwnerId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = FileId, FileName = "rapor.pdf", FolderId = FolderId, OwnerId = OwnerId });
        _uow.FolderRepo.Items.Add(new Folder { Id = ViewerRootId, Name = "Dosyalarım", OwnerId = ViewerId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = ViewerFileId, FileName = "kendi.txt", FolderId = ViewerRootId, OwnerId = ViewerId });
        _permissions = new PermissionService(_uow);
    }

    [Fact]
    public async Task Viewer_PaylasilanDosyadaYalnizcaOkur()
    {
        await _permissions.GrantFileAccessAsync(OwnerId, FileId, ViewerId, FileAction.All);

        Assert.True(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Read));
        Assert.False(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Write));
        Assert.False(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Delete));
        Assert.False(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Share));
    }

    [Fact]
    public async Task Viewer_PaylasilanKlasordeYalnizcaOkur()
    {
        await _permissions.GrantFolderAccessAsync(OwnerId, FolderId, ViewerId, FileAction.Read | FileAction.Write);

        Assert.True(await _permissions.CanAccessFolderAsync(ViewerId, SubFolderId, FileAction.Read));
        Assert.False(await _permissions.CanAccessFolderAsync(ViewerId, SubFolderId, FileAction.Write));
        Assert.True(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Read));
        Assert.False(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Write));
    }

    [Fact]
    public async Task Viewer_KendiDosyalarindaHerSeyiYapar()
    {
        Assert.True(await _permissions.CanAccessFileAsync(ViewerId, ViewerFileId, FileAction.All));
        Assert.True(await _permissions.CanAccessFolderAsync(ViewerId, ViewerRootId, FileAction.All));
    }

    [Fact]
    public async Task EditorYapilinca_VerilenIzinlerHemenGecerli()
    {
        await _permissions.GrantFileAccessAsync(OwnerId, FileId, ViewerId, FileAction.Read | FileAction.Delete);
        Assert.False(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Delete));

        _uow.UserRepo.Items.Single(u => u.Id == ViewerId).RoleId = 2;

        Assert.True(await _permissions.CanAccessFileAsync(ViewerId, FileId, FileAction.Delete));
    }

    [Fact]
    public async Task RolSiniri_ViewerOkuma_EditorHepsi_YokKullaniciHicbiri()
    {
        Assert.Equal(FileAction.Read, await _permissions.GetRoleLimitAsync(ViewerId));
        Assert.Equal(FileAction.All, await _permissions.GetRoleLimitAsync(OwnerId));
        Assert.Equal(FileAction.None, await _permissions.GetRoleLimitAsync(99));
    }

    [Fact]
    public async Task BenimlePaylasilanlar_ViewerIcinGecerliIzniGosterir()
    {
        var sharing = new SharingService(_uow, _permissions, new NullPublisher());
        await _permissions.GrantFileAccessAsync(OwnerId, FileId, ViewerId, FileAction.Read | FileAction.Delete);

        var item = Assert.Single(await sharing.GetSharedWithMeAsync(ViewerId));

        Assert.Equal(FileAction.Read, item.Actions);
    }

    private sealed class NullPublisher : IEventPublisher
    {
        public Task PublishAsync(VaultEvent e) => Task.CompletedTask;
    }
}
