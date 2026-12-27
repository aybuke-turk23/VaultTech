using VaultTech.Business.Tree;
using VaultTech.Entities;
using VaultTech.Tests.Fakes;

namespace VaultTech.Tests;

public class FolderTreeTests
{
    private const int UserId = 1, OtherUserId = 2;

    // Ağaç: Dosyalarım(100) > [Raporlar(101) > [Eski(102) > c.txt 50], a.pdf 1000], b.png 200
    private readonly FakeUnitOfWork _uow = new();
    private readonly FolderTreeService _service;

    public FolderTreeTests()
    {
        _uow.FolderRepo.Items.Add(new Folder { Id = 100, Name = "Dosyalarım", OwnerId = UserId });
        _uow.FolderRepo.Items.Add(new Folder { Id = 101, Name = "Raporlar", ParentId = 100, OwnerId = UserId });
        _uow.FolderRepo.Items.Add(new Folder { Id = 102, Name = "Eski", ParentId = 101, OwnerId = UserId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = 1, FileName = "a.pdf", SizeBytes = 1000, FolderId = 101, OwnerId = UserId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = 2, FileName = "b.png", SizeBytes = 200, FolderId = 100, OwnerId = UserId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = 3, FileName = "c.txt", SizeBytes = 50, FolderId = 102, OwnerId = UserId });

        // Başka kullanıcının ağacı karışmamalı.
        _uow.FolderRepo.Items.Add(new Folder { Id = 200, Name = "Dosyalarım", OwnerId = OtherUserId });
        _uow.FileRepo.Items.Add(new VaultFile { Id = 9, FileName = "x.zip", SizeBytes = 9999, FolderId = 200, OwnerId = OtherUserId });

        _service = new FolderTreeService(_uow);
    }

    [Fact]
    public async Task Agac_BoyutlariDogruToplar()
    {
        var tree = await _service.GetTreeAsync(UserId);

        Assert.Equal(1250L, tree.SizeBytes);
        var reports = (FolderNode)tree.Children[0];
        Assert.Equal(1050L, reports.SizeBytes);
    }

    [Fact]
    public async Task Agac_DosyaSayisiniDogruToplar()
    {
        var tree = await _service.GetTreeAsync(UserId);

        Assert.Equal(3, tree.FileCount);
    }

    [Fact]
    public async Task Agac_KlasorlerOnceSonraDosyalar()
    {
        var tree = await _service.GetTreeAsync(UserId);

        Assert.Equal(2, tree.Children.Count);
        Assert.True(tree.Children[0].IsFolder);
        Assert.Equal("Raporlar", tree.Children[0].Name);
        Assert.False(tree.Children[1].IsFolder);
        Assert.Equal("b.png", tree.Children[1].Name);
        Assert.Equal(100, tree.Children[1].ParentId);
    }

    [Fact]
    public async Task Agac_BaskaKullanicininDosyalariniIcermez()
    {
        var tree = await _service.GetTreeAsync(UserId);

        Assert.Equal(100, tree.Id);
        Assert.Null(tree.ParentId);
    }

    [Fact]
    public async Task KokKlasorYoksa_HataVerir()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GetTreeAsync(99));
    }

    [Fact]
    public async Task AltAgac_VerilenKlasordenBaslar()
    {
        var sub = await _service.GetSubtreeAsync(101);

        Assert.Equal("Raporlar", sub.Name);
        Assert.Equal(100, sub.ParentId);
        Assert.Equal(1050L, sub.SizeBytes);
        Assert.Equal("Eski", Assert.Single(sub.Children.OfType<FolderNode>()).Name);
    }

    [Fact]
    public async Task AltAgac_OlmayanKlasor_HataVerir()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GetSubtreeAsync(999));
    }

    [Fact]
    public void BosKlasor_SifirDondurur()
    {
        var empty = new FolderNode(new Folder { Id = 5, Name = "Boş" });

        Assert.Equal(0L, empty.SizeBytes);
        Assert.Equal(0, empty.FileCount);
    }
}
