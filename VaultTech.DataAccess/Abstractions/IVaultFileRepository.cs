using VaultTech.Entities;

namespace VaultTech.DataAccess.Abstractions;

public interface IVaultFileRepository : IRepository<VaultFile>
{
    /// <summary>
    /// Dosyayı ve ona bağlı KeyRecord'u birlikte silinmek üzere işaretler.
    /// </summary>
    void RemoveWithKey(VaultFile file);
}
