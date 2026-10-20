using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OmidBank.Common.Seedwork;

namespace OmidBank.Common.Base;

/// <summary>EF Core repository over one DbSet of <typeparamref name="TContext"/>.</summary>
public class BaseGenericRepository<TContext, TEntity, TKey> : IBaseGenericRepository<TEntity, TKey>
    where TContext : DbContext
    where TEntity : class
{
    protected readonly TContext _context;
    protected readonly DbSet<TEntity> _entity;

    public BaseGenericRepository(TContext context)
    {
        _context = context;
        _entity = context.Set<TEntity>();
    }

    public IQueryable<TEntity> GetQueryable() => _entity;

    public async Task<TEntity> GetByIdAsync(TKey id, CancellationToken cancellationToken)
        => await _entity.FindAsync([id], cancellationToken);

    public Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken)
        => _entity.ToListAsync(cancellationToken);

    public Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken)
        => _entity.FirstOrDefaultAsync(predicate, cancellationToken);

    public Task<List<TEntity>> WhereAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken)
        => _entity.Where(predicate).ToListAsync(cancellationToken);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken)
        => _entity.AnyAsync(predicate, cancellationToken);

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken)
        => await _entity.AddAsync(entity, cancellationToken);

    public Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken)
        => _entity.AddRangeAsync(entities, cancellationToken);

    public void Update(TEntity entity) => _entity.Update(entity);

    public void Remove(TEntity entity) => _entity.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        => _context.SaveChangesAsync(cancellationToken);
}
