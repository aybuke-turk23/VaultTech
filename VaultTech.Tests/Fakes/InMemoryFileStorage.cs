using VaultTech.Business.Files;

namespace VaultTech.Tests.Fakes;

/// <summary>Testler için diske yazmadan bellekte tutan depo.</summary>
public class InMemoryFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Files { get; } = new();

    public Task<string> SaveAsync(byte[] data)
    {
        var name = Guid.NewGuid().ToString("N");
        Files[name] = data;
        return Task.FromResult(name);
    }

    public Task<byte[]> ReadAsync(string storedName) =>
        Files.TryGetValue(storedName, out var data)
            ? Task.FromResult(data)
            : throw new FileNotFoundException(storedName);

    public Task DeleteAsync(string storedName)
    {
        Files.Remove(storedName);
        return Task.CompletedTask;
    }
}
