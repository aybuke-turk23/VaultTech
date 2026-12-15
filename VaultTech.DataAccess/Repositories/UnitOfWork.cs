using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.DataAccess.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly VaultTechDbContext _context;

    private IRepository<User>? _users;
    private IRepository<Role>? _roles;
    private IRepository<Folder>? _folders;
    private IVaultFileRepository? _vaultFiles;
    private IRepository<KeyRecord>? _keyRecords;
    private IRepository<Permission>? _permissions;
    private IRepository<AuditLog>? _auditLogs;

    public UnitOfWork(VaultTechDbContext context)
    {
        _context = context;
    }

    public IRepository<User> Users => _users ??= new Repository<User>(_context);
    public IRepository<Role> Roles => _roles ??= new Repository<Role>(_context);
    public IRepository<Folder> Folders => _folders ??= new Repository<Folder>(_context);
    public IVaultFileRepository VaultFiles => _vaultFiles ??= new VaultFileRepository(_context);
    public IRepository<KeyRecord> KeyRecords => _keyRecords ??= new Repository<KeyRecord>(_context);
    public IRepository<Permission> Permissions => _permissions ??= new Repository<Permission>(_context);
    public IRepository<AuditLog> AuditLogs => _auditLogs ??= new Repository<AuditLog>(_context);

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
