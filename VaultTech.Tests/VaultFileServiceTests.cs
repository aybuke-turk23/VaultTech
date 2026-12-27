using System.Security.Cryptography;
using System.Text;
using VaultTech.Business.Files;
using VaultTech.Business.Processing;
using VaultTech.Business.Security;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class VaultFileServiceTests
{
    private const int UserId = 1, FolderId = 100, OtherFolderId = 101;

    private readonly FakeUnitOfWork _uow = new();
    private readonly InMemoryFileStorage _storage = new();
    private readonly VaultFileService _service;

    public VaultFileServiceTests()
    {
        _uow.UserRepo.Items.Add(new User { Id = UserId, UserName = "meral" });
        _uow.FolderRepo.Items.Add(new Folder { Id = FolderId, Name = "Dosyalarım", OwnerId = UserId });
        _uow.FolderRepo.Items.Add(new Folder { Id = OtherFolderId, Name = "Diğer", ParentId = FolderId, OwnerId = UserId });

        var strategy = new AesEncryptionStrategy();
        var protector = new MasterKeyProtector(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        _service = new VaultFileService(_uow, new FileProcessorFactory(strategy), _storage, protector, strategy);
    }

    private async Task<VaultFile> UploadAsync(string name, string type, byte[] content, int id, int folderId = FolderId)
    {
        var file = await _service.UploadAsync(UserId, folderId, name, type, content);
        file.Id = id; // Sahte depo Id atamaz.
        return file;
    }

    [Fact]
    public async Task YukleIndir_AyniIcerigiVerir()
    {
        var content = RandomNumberGenerator.GetBytes(5000);
        await UploadAsync("foto.png", "image/png", content, id: 1);

        var download = await _service.DownloadAsync(UserId, 1);

        Assert.Equal("foto.png", download.FileName);
        Assert.Equal("image/png", download.ContentType);
        Assert.Equal(content, download.Content);
    }

    [Fact]
    public async Task Yukleme_DiskeSifreliVeGuidAdiylaYazar()
    {
        var content = Encoding.UTF8.GetBytes("çok gizli içerik çok gizli içerik");
        var file = await UploadAsync("not.txt", "text/plain", content, id: 1);

        var stored = Assert.Single(_storage.Files);
        Assert.Equal(file.StoredPath, stored.Key);
        Assert.True(Guid.TryParseExact(stored.Key, "N", out _));
        Assert.DoesNotContain("gizli", Encoding.UTF8.GetString(stored.Value));
        Assert.Equal(content.Length, file.SizeBytes);
        Assert.Equal("AES-256-GCM", file.KeyRecord.Algorithm);
    }

    [Fact]
    public async Task MetinIndirme_FiligranEkler()
    {
        await UploadAsync("not.txt", "text/plain", Encoding.UTF8.GetBytes("merhaba"), id: 1);

        var text = Encoding.UTF8.GetString((await _service.DownloadAsync(UserId, 1)).Content);

        Assert.StartsWith("merhaba", text);
        Assert.Contains("Bu dosyayı meral", text);
    }

    [Fact]
    public async Task DegistirilmisDosya_IndirilemezHataVerir()
    {
        var file = await UploadAsync("a.bin", "application/octet-stream", new byte[] { 1, 2, 3 }, id: 1);
        _storage.Files[file.StoredPath][^1] ^= 1;

        await Assert.ThrowsAnyAsync<CryptographicException>(() => _service.DownloadAsync(UserId, 1));
    }

    [Fact]
    public async Task Yukleme_BuyukVeyaBosDosyayiReddeder()
    {
        var tooBig = new byte[VaultFileLimits.MaxFileSizeBytes + 1];

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UploadAsync(UserId, FolderId, "b.bin", "", tooBig));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UploadAsync(UserId, FolderId, "b.bin", "", []));
        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task Yukleme_OlmayanKlasor_HataVerir()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.UploadAsync(UserId, 999, "a.txt", "text/plain", new byte[] { 1 }));
    }

    [Fact]
    public async Task Yukleme_YoluAtipYalnizcaDosyaAdiniSaklar()
    {
        var file = await UploadAsync(@"C:\Users\x\..\rapor.pdf", "application/pdf", new byte[] { 1 }, id: 1);

        Assert.Equal("rapor.pdf", file.FileName);
    }

    [Fact]
    public async Task Silme_KaydiVeDiskiTemizler()
    {
        await UploadAsync("a.txt", "text/plain", new byte[] { 1 }, id: 1);

        await _service.DeleteAsync(UserId, 1);

        Assert.Empty(_uow.FileRepo.Items);
        Assert.Empty(_storage.Files);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DownloadAsync(UserId, 1));
    }

    [Fact]
    public async Task YeniSurum_IcerigiDegistirirEskiKopyayiSiler()
    {
        var file = await UploadAsync("not.bin", "application/octet-stream", new byte[] { 1, 2, 3 }, id: 1);
        var oldStored = file.StoredPath;
        var oldKey = file.KeyRecord.EncryptedKey;
        var newContent = RandomNumberGenerator.GetBytes(4000);

        var updated = await _service.ReplaceAsync(UserId, 1, "image/png", newContent);

        Assert.Equal("not.bin", updated.FileName);
        Assert.Equal(FolderId, updated.FolderId);
        Assert.Equal(newContent.Length, updated.SizeBytes);
        Assert.Equal("image/png", updated.ContentType);
        Assert.NotEqual(oldKey, updated.KeyRecord.EncryptedKey);
        var stored = Assert.Single(_storage.Files);
        Assert.NotEqual(oldStored, stored.Key);
        Assert.Equal(newContent, (await _service.DownloadAsync(UserId, 1)).Content);
    }

    [Fact]
    public async Task YeniSurum_BosVeyaOlmayanDosyayiReddeder()
    {
        await UploadAsync("a.bin", "", new byte[] { 1 }, id: 1);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ReplaceAsync(UserId, 1, "", []));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ReplaceAsync(UserId, 999, "", new byte[] { 1 }));
        Assert.Single(_storage.Files);
    }

    [Fact]
    public async Task Listeleme_YalnizcaKlasordekileriSiraliVerir()
    {
        await UploadAsync("b.txt", "text/plain", new byte[] { 1 }, id: 1);
        await UploadAsync("a.txt", "text/plain", new byte[] { 1 }, id: 2);
        await UploadAsync("c.txt", "text/plain", new byte[] { 1 }, id: 3, folderId: OtherFolderId);

        var files = await _service.ListAsync(UserId, FolderId);

        Assert.Equal(new[] { "a.txt", "b.txt" }, files.Select(f => f.FileName).ToArray());
    }
}
