using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.DataAccess.Repositories;

public class VaultFileRepository : Repository<VaultFile>, IVaultFileRepository
{
    public VaultFileRepository(VaultTechDbContext context) : base(context)
    {
    }

    public void RemoveWithKey(VaultFile file)
    {
        // KeyRecord yüklenmemiş olabilir: önce izlenen örneği ara, yoksa yalnızca Id'li bir örnek ekle.
        var key = file.KeyRecord
                  ?? Context.KeyRecords.Local.FirstOrDefault(k => k.Id == file.KeyRecordId)
                  ?? Context.KeyRecords.Attach(new KeyRecord { Id = file.KeyRecordId }).Entity;

        DbSet.Remove(file);
        Context.KeyRecords.Remove(key);
    }
}
