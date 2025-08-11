using System.Linq.Expressions;

namespace CashedRepositorySample.Application.Abstractions.Data;

public interface IReadRepository<TEntity> where TEntity : class
{
    /// <summary>
    /// Returns an <see cref="IQueryable{TEntity}"/> for advanced scenarios.
    /// Use AsNoTracking when you are reading data only.
    /// </summary>
    IQueryable<TEntity> Query(bool asNoTracking = true);

    /// <summary>
    /// Finds an entity by its key values (supports composite keys).
    /// </summary>
    Task<TEntity?> GetByIdAsync(CancellationToken cancellationToken = default, params object[] keyValues);

    /// <summary>
    /// Returns all entities.
    /// </summary>
    Task<List<TEntity>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns entities filtered by a predicate.
    /// </summary>
    Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// True if any entity matches the predicate (or any entity exists if predicate is null).
    /// </summary>
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the count of entities matching the predicate (or all entities if predicate is null).
    /// </summary>
    Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);
   
    Task<PagedResult<TEntity>> PageAsync(
        int page,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? orderBy = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<TEntity>> PageAsync(
        PageRequest request,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? orderBy = null,
        CancellationToken cancellationToken = default)
        => PageAsync(request.PageNormalized, request.PageSizeNormalized, predicate, orderBy, cancellationToken);
}