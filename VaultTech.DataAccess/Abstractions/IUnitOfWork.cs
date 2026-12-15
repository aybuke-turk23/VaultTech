using VaultTech.Entities;

namespace VaultTech.DataAccess.Abstractions;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Role> Roles { get; }
    IRepository<Folder> Folders { get; }
    IVaultFileRepository VaultFiles { get; }
    IRepository<KeyRecord> KeyRecords { get; }
    IRepository<Permission> Permissions { get; }
    IRepository<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync();
}
