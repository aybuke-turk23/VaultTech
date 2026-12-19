namespace VaultTech.Business.Files;

/// <summary>Dosyaları diskte, verilen klasörde (vault-storage/) saklar.</summary>
public class DiskFileStorage : IFileStorage
{
    private readonly string _root;

    public DiskFileStorage(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        _root = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var name = Guid.NewGuid().ToString("N");
        await File.WriteAllBytesAsync(PathFor(name), data);
        return name;
    }

    public async Task<byte[]> ReadAsync(string storedName)
    {
        var path = PathFor(storedName);
        if (!File.Exists(path))
            throw new FileNotFoundException("Şifreli dosya diskte bulunamadı.", storedName);
        return await File.ReadAllBytesAsync(path);
    }

    public Task DeleteAsync(string storedName)
    {
        var path = PathFor(storedName);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    // Yalnızca GUID adlarını kabul eder; "../" gibi adlarla klasör dışına çıkılamaz.
    private string PathFor(string storedName)
    {
        if (!Guid.TryParseExact(storedName, "N", out _))
            throw new ArgumentException("Geçersiz dosya adı.", nameof(storedName));
        return Path.Combine(_root, storedName);
    }
}
