using CashedRepositorySample.Application.Abstractions.Cashing;
using CashedRepositorySample.Application.Abstractions.Data;
using CashedRepositorySample.Persistence.Statics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Linq.Expressions;

namespace CashedRepositorySample.Persistence.Repositories;

public sealed class CachingRepositoryDecorator<TEntity> : IRepository<TEntity> where TEntity : class
{
    #region Constructor
    private readonly ILogger<CachingRepositoryDecorator<TEntity>> _log;
    private readonly IRepository<TEntity> _inner;
    private readonly IDistributedCache _cache;
    private readonly ICacheSerializer _serializer;
    private readonly ICacheVersionProvider _version;
    private readonly DistributedCacheEntryOptions _options;
    private static readonly string EntityName = typeof(TEntity).Name;

    public CachingRepositoryDecorator(
        IRepository<TEntity> inner,
        IDistributedCache cache,
        ICacheSerializer serializer,
        ICacheVersionProvider version,
        IOptions<CacheSettings> settings, ILogger<CachingRepositoryDecorator<TEntity>> log // simple config holder
    )
    {
        _inner = inner;
        _cache = cache;
        _serializer = serializer;
        _version = version;
        _log = log;
        _options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(settings.Value.AbsoluteMinutes),
            SlidingExpiration = TimeSpan.FromMinutes(settings.Value.SlidingMinutes)
        };
    }

    #endregion

    public IQueryable<TEntity> Query(bool asNoTracking = true) => _inner.Query(asNoTracking);

    public async Task<TEntity?> GetByIdAsync(CancellationToken ct = default, params object[] keyValues)
    {
        // We only support single-key GetById in cache (common case). Fall back if composite keys.
        if (keyValues.Length != 1) return await _inner.GetByIdAsync(ct, keyValues);

        var id = keyValues[0];
        var ver = await _version.GetVersionAsync(EntityName, ct);
        var key = $"v{ver}:{EntityName}:id:{id}";

        _log.LogInformation("CACHE-GET {Key}", key);
        var cached = await _cache.GetStringAsync(key, ct);
        if (cached is not null) return _serializer.Deserialize<TEntity>(cached);

        var entity = await _inner.GetByIdAsync(ct, keyValues);
        if (entity is not null)
        {
            _log.LogInformation("CACHE-SET {Key}", key);
            await _cache.SetStringAsync(key, _serializer.Serialize(entity), _options, ct);
        }
          

        return entity;

    }

    public Task<List<TEntity>> ListAsync(CancellationToken ct = default)
       => _inner.ListAsync(ct);

    public Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default)
        => _inner.ListAsync(predicate, ct);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default)
        => _inner.AnyAsync(predicate, ct);

    public Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default)
        => _inner.CountAsync(predicate, ct);

    public async Task<PagedResult<TEntity>> PageAsync(
        int page,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? orderBy = null,
        CancellationToken cancellationToken = default)
    {
        // Build a stable key from inputs. We include a hash of predicate/order to avoid collisions.
        var ver = await _version.GetVersionAsync(EntityName, cancellationToken);
        var predHash = predicate?.ToString().GetHashCode() ?? 0;
        var ordHash = orderBy?.Method?.GetHashCode() ?? 0;
        var key = $"v{ver}:{EntityName}:pg:{page}:{pageSize}:{predHash}:{ordHash}";

        var str = await _cache.GetStringAsync(key, cancellationToken);
        if (str is not null)
            return _serializer.Deserialize<PagedResult<TEntity>>(str)!;

        var result = await _inner.PageAsync(page, pageSize, predicate, orderBy, cancellationToken);
        await _cache.SetStringAsync(key, _serializer.Serialize(result), _options, cancellationToken);
        return result;
    }

    public Task<PagedResult<TEntity>> PageAsync(
        PageRequest request,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? orderBy = null,
        CancellationToken cancellationToken = default)
        => PageAsync(request.Page, request.PageSize, predicate, orderBy, cancellationToken);

    // --------- WRITES (invalidate by bumping version) ---------
    public async Task AddAsync(TEntity entity, CancellationToken ct = default)
    {
        await _inner.AddAsync(entity, ct);
        await InvalidateTypeAsync(ct);
    }

    public async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken ct = default)
    {
        await _inner.AddRangeAsync(entities, ct);
        await InvalidateTypeAsync(ct);
    }

    public void Update(TEntity entity)
    {
        _inner.Update(entity);
        // version will be bumped when SaveChangesAsync is called if you prefer central invalidation,
        // but doing it here makes cache consistent across units of work that read-before-save.
        // Choose one strategy; see note below.
    }

    public void UpdateRange(IEnumerable<TEntity> entities)
    {
        _inner.UpdateRange(entities);
    }

    public void Remove(TEntity entity)
    {
        _inner.Remove(entity);
    }

    public void RemoveRange(IEnumerable<TEntity> entities)
    {
        _inner.RemoveRange(entities);
    }

    public void Attach(TEntity entity) => _inner.Attach(entity);

    private Task InvalidateTypeAsync(CancellationToken ct) => _version.BumpVersionAsync(EntityName, ct);
}

