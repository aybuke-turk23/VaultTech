using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VaultTech.DataAccess.Abstractions;

namespace VaultTech.DataAccess.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly VaultTechDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(VaultTechDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id) => await DbSet.FindAsync(id);

    public async Task<IReadOnlyList<T>> GetAllAsync() => await DbSet.ToListAsync();

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        await DbSet.Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await DbSet.AddAsync(entity);

    public void Update(T entity) => DbSet.Update(entity);

    public void Remove(T entity) => DbSet.Remove(entity);
}
