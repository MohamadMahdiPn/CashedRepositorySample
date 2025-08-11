using System.Linq.Expressions;
using System.Reflection;
using CashedRepositorySample.Application.Abstractions.Data;
using CashedRepositorySample.Persistence.Statics;
using Microsoft.EntityFrameworkCore;

namespace CashedRepositorySample.Persistence.Repositories;

public class GenericRepository<TEntity> : IRepository<TEntity> where TEntity : class
{
    #region Constructor

    private readonly DbContext _dbContext;
    private readonly DbSet<TEntity> _dbSet;
    public GenericRepository(DbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _dbSet = _dbContext.Set<TEntity>();
    }

    #endregion

    #region Query

    public IQueryable<TEntity> Query(bool asNoTracking = true) => asNoTracking ? _dbSet.AsNoTracking() : _dbSet.AsQueryable();

    #endregion

    #region GetById
    public async Task<TEntity?> GetByIdAsync(CancellationToken cancellationToken = default, params object[] keyValues)
    {
        var valueTask = _dbSet.FindAsync(keyValues, cancellationToken);
        return await valueTask.ConfigureAwait(false);
    }
    #endregion

    #region ListAsync

    public Task<List<TEntity>> ListAsync(CancellationToken cancellationToken = default)
        => Query(asNoTracking: true).ToListAsync(cancellationToken);

    public Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => Query(asNoTracking: true).Where(predicate).ToListAsync(cancellationToken);

    #endregion

    #region Any

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default)
        => predicate is null
            ? Query(asNoTracking: true).AnyAsync(cancellationToken)
            : Query(asNoTracking: true).AnyAsync(predicate, cancellationToken);

    #endregion

    #region CountAsync

    public Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default)
        => predicate is null
            ? Query(asNoTracking: true).CountAsync(cancellationToken)
            : Query(asNoTracking: true).CountAsync(predicate, cancellationToken);

    #endregion

    #region Add

    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        => _dbSet.AddAsync(entity, cancellationToken).AsTask();

    public Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        => _dbSet.AddRangeAsync(entities, cancellationToken);


    #endregion

    #region Update

    public void Update(TEntity entity) => _dbSet.Update(entity);

    public void UpdateRange(IEnumerable<TEntity> entities) => _dbSet.UpdateRange(entities);

    #endregion

    #region Remove

    public void Remove(TEntity entity) => _dbSet.Remove(entity);

    public void RemoveRange(IEnumerable<TEntity> entities) => _dbSet.RemoveRange(entities);

    #endregion

    #region Attach

    public void Attach(TEntity entity) => _dbSet.Attach(entity);

    #endregion

    #region Pagination

    public async Task<PagedResult<TEntity>> PageAsync(
        int page,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? orderBy = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TEntity> q = Query(asNoTracking: true);
        if (predicate is not null)
            q = q.Where(predicate);

        // If no explicit ordering was provided, try to order by a key to make paging deterministic.
        if (orderBy is not null)
        {
            q = orderBy(q);
        }
        else
        {
            // Try to order by a property named "Id" if present.
            var idProp = typeof(TEntity).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (idProp is not null)
            {
                q = q.OrderBy(e => EF.Property<object>(e, idProp.Name));
            }
        }

        return await q.ToPagedResultAsync(page, pageSize, cancellationToken).ConfigureAwait(false);
    }

    #endregion

}