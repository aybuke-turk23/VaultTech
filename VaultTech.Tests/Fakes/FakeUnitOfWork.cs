using System.Linq.Expressions;
using VaultTech.DataAccess.Abstractions;
using VaultTech.Entities;

namespace VaultTech.Tests.Fakes;

/// <summary>Testler için veritabanı yerine bellekteki listeleri kullanan sahte depo.</summary>
public class FakeRepository<T> : IRepository<T> where T : class
{
    public List<T> Items { get; } = new();
    private readonly Func<T, int> _getId;

    public FakeRepository(Func<T, int> getId) => _getId = getId;

    public Task<T?> GetByIdAsync(int id) => Task.FromResult(Items.FirstOrDefault(x => _getId(x) == id));
    public Task<IReadOnlyList<T>> GetAllAsync() => Task.FromResult<IReadOnlyList<T>>(Items.ToList());
    public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        Task.FromResult<IReadOnlyList<T>>(Items.Where(predicate.Compile()).ToList());
    public Task AddAsync(T entity) { Items.Add(entity); return Task.CompletedTask; }
    public void Update(T entity) { }
    public void Remove(T entity) => Items.Remove(entity);
}

public class FakeVaultFileRepository : FakeRepository<VaultFile>, IVaultFileRepository
{
    public FakeVaultFileRepository() : base(f => f.Id) { }
    public void RemoveWithKey(VaultFile file) => Items.Remove(file);
}

public class FakeUnitOfWork : IUnitOfWork
{
    public FakeRepository<User> UserRepo { get; } = new(x => x.Id);
    public FakeRepository<Role> RoleRepo { get; } = new(x => x.Id);
    public FakeRepository<Folder> FolderRepo { get; } = new(x => x.Id);
    public FakeVaultFileRepository FileRepo { get; } = new();
    public FakeRepository<KeyRecord> KeyRepo { get; } = new(x => x.Id);
    public FakeRepository<Permission> PermissionRepo { get; } = new(x => x.Id);
    public FakeRepository<AuditLog> AuditRepo { get; } = new(x => x.Id);

    public IRepository<User> Users => UserRepo;
    public IRepository<Role> Roles => RoleRepo;
    public IRepository<Folder> Folders => FolderRepo;
    public IVaultFileRepository VaultFiles => FileRepo;
    public IRepository<KeyRecord> KeyRecords => KeyRepo;
    public IRepository<Permission> Permissions => PermissionRepo;
    public IRepository<AuditLog> AuditLogs => AuditRepo;

    public int SaveCount { get; private set; }
    public Task<int> SaveChangesAsync() { SaveCount++; return Task.FromResult(0); }
    public void Dispose() { }
}
