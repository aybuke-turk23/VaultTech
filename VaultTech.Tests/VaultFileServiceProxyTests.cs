using VaultTech.Business;
using VaultTech.Business.Events;
using VaultTech.Business.Files;
using VaultTech.Business.Permissions;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class VaultFileServiceProxyTests
{
    private const int AdminId = 1, OwnerId = 2, OtherId = 3, FolderId = 100, FileId = 10, SecretFileId = 11;

    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeFileService _inner = new();
    private readonly RecordingPublisher _events = new();
    private readonly PermissionService _permissions;
    private readonly VaultFileServiceProxy _proxy;

    public VaultFileServiceProxyTests()
    {
        _uow.RoleRepo.Items.Add(new Role { Id = 1, Name = RoleNames.Admin });
        _uow.RoleRepo.Items.Add(new Role { Id = 2, Name = RoleNames.Editor });
        _uow.UserRepo.Items.Add(new User { Id = AdminId, UserName = "admin", RoleId = 1 });
        _uow.UserRepo.Items.Add(new User { Id = OwnerId, UserName = "sahip", RoleId = 2 });
        _uow.UserRepo.Items.Add(new User { Id = OtherId, UserName = "diger", RoleId = 2 });
        _uow.FolderRepo.Items.Add(new Folder { Id = FolderId, Name = "Dosyalarım", OwnerId = OwnerId });

        var file = new VaultFile { Id = FileId, FileName = "rapor.pdf", FolderId = FolderId, OwnerId = OwnerId };
        var secret = new VaultFile { Id = SecretFileId, FileName = "gizli.txt", FolderId = FolderId, OwnerId = OwnerId };
        _uow.FileRepo.Items.AddRange([file, secret]);
        _inner.Files.AddRange([file, secret]);

        _permissions = new PermissionService(_uow);
        _proxy = new VaultFileServiceProxy(_inner, _permissions, _events);
    }

    [Fact]
    public async Task IzinsizKullanici_IndiremezVeGercekServiseUlasamaz()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _proxy.DownloadAsync(OtherId, FileId));

        Assert.Empty(_inner.Calls);
    }

    [Fact]
    public async Task ReddedilenErisim_KayitaGecer()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _proxy.DownloadAsync(OtherId, FileId));

        var e = Assert.Single(_events.Received);
        Assert.Equal(VaultEventActions.FileDownload, e.Action);
        Assert.False(e.Success);
        Assert.Equal(OtherId, e.UserId);
    }

    [Fact]
    public async Task Sahip_KendiDosyasiniIndirir()
    {
        var result = await _proxy.DownloadAsync(OwnerId, FileId);

        Assert.Equal("rapor.pdf", result.FileName);
        Assert.Equal(new[] { "Download:10" }, _inner.Calls);
        Assert.True(Assert.Single(_events.Received).Success);
    }

    [Fact]
    public async Task Admin_HerZamanGecer()
    {
        await _proxy.DeleteAsync(AdminId, FileId);

        Assert.Equal(new[] { "Delete:10" }, _inner.Calls);
        Assert.Equal("rapor.pdf", _events.Received[^1].Details); // Denetim kaydında silinen dosyanın adı görünür.
    }

    [Fact]
    public async Task OkumaIzniSilmeyeYetmez()
    {
        await _permissions.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Read);

        await _proxy.DownloadAsync(OtherId, FileId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _proxy.DeleteAsync(OtherId, FileId));
        Assert.Equal(new[] { "Download:10" }, _inner.Calls);
    }

    [Fact]
    public async Task Yukleme_KlasordeYazmaIzniIster()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _proxy.UploadAsync(OtherId, FolderId, "a.txt", "text/plain", [1, 2, 3]));

        await _permissions.GrantFolderAccessAsync(OwnerId, FolderId, OtherId, FileAction.Write);
        var uploaded = await _proxy.UploadAsync(OtherId, FolderId, "a.txt", "text/plain", [1, 2, 3]);

        Assert.Equal("a.txt", uploaded.FileName);
        Assert.Equal(VaultEventActions.FileUpload, _events.Received[^1].Action);
        Assert.True(_events.Received[^1].Success);
    }

    [Fact]
    public async Task YeniSurum_DosyadaYazmaIzniIster()
    {
        await _permissions.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Read);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _proxy.ReplaceAsync(OtherId, FileId, "application/pdf", [1, 2]));
        Assert.Equal(VaultEventActions.FileReplace, _events.Received[^1].Action);
        Assert.False(_events.Received[^1].Success);
        Assert.Empty(_inner.Calls);

        await _permissions.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Write);
        await _proxy.ReplaceAsync(OtherId, FileId, "application/pdf", [1, 2]);

        Assert.Equal(new[] { "Replace:10" }, _inner.Calls);
        Assert.True(_events.Received[^1].Success);
    }

    [Fact]
    public async Task YeniSurum_KlasordekiYazmaIzniDosyayaGecer()
    {
        await _permissions.GrantFolderAccessAsync(OwnerId, FolderId, OtherId, FileAction.Write);

        await _proxy.ReplaceAsync(OtherId, SecretFileId, "text/plain", [1]);

        Assert.Equal(new[] { "Replace:11" }, _inner.Calls);
    }

    [Fact]
    public async Task Liste_OkumaIzniOlmayanDosyalariAyiklar()
    {
        await _permissions.GrantFileAccessAsync(OwnerId, FileId, OtherId, FileAction.Read);

        var forOther = await _proxy.ListAsync(OtherId, FolderId);
        var forOwner = await _proxy.ListAsync(OwnerId, FolderId);

        Assert.Equal(new[] { FileId }, forOther.Select(f => f.Id));
        Assert.Equal(2, forOwner.Count);
    }

    [Fact]
    public async Task UcReddedilenErisim_GuvenlikUyarisiUretir()
    {
        var publisher = new EventPublisher(new IVaultEventObserver[]
        {
            new AuditLogObserver(_uow),
            new SecurityAlertObserver(new FailedAttemptTracker(TimeProvider.System), _uow)
        });
        var proxy = new VaultFileServiceProxy(_inner, _permissions, publisher);

        for (var i = 0; i < 3; i++)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => proxy.DownloadAsync(OtherId, FileId));

        Assert.Contains(_uow.AuditRepo.Items, l => l.Action == VaultEventActions.SecurityAlert);
    }

    /// <summary>Gerçek dosya servisi yerine geçen sahte servis; hangi çağrıların ona ulaştığını kaydeder.</summary>
    private sealed class FakeFileService : IVaultFileService
    {
        public List<VaultFile> Files { get; } = new();
        public List<string> Calls { get; } = new();

        public Task<VaultFile> UploadAsync(int userId, int folderId, string fileName, string contentType, byte[] content)
        {
            Calls.Add($"Upload:{fileName}");
            var file = new VaultFile { Id = 50, FileName = fileName, FolderId = folderId, OwnerId = userId, SizeBytes = content.Length };
            Files.Add(file);
            return Task.FromResult(file);
        }

        public Task<VaultFile> ReplaceAsync(int userId, int fileId, string contentType, byte[] content)
        {
            Calls.Add($"Replace:{fileId}");
            var f = Files.Single(x => x.Id == fileId);
            f.SizeBytes = content.Length;
            return Task.FromResult(f);
        }

        public Task<DownloadedFile> DownloadAsync(int userId, int fileId)
        {
            Calls.Add($"Download:{fileId}");
            var f = Files.Single(x => x.Id == fileId);
            return Task.FromResult(new DownloadedFile(f.FileName, "application/octet-stream", []));
        }

        public Task<VaultFile> DeleteAsync(int userId, int fileId)
        {
            Calls.Add($"Delete:{fileId}");
            return Task.FromResult(Files.Single(x => x.Id == fileId));
        }

        public Task<IReadOnlyList<VaultFile>> ListAsync(int userId, int folderId) =>
            Task.FromResult<IReadOnlyList<VaultFile>>(Files.Where(f => f.FolderId == folderId).ToList());
    }

    private sealed class RecordingPublisher : IEventPublisher
    {
        public List<VaultEvent> Received { get; } = new();
        public Task PublishAsync(VaultEvent e) { Received.Add(e); return Task.CompletedTask; }
    }
}
