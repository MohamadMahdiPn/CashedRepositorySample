using CashedRepositorySample.Application.Abstractions.Cashing;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;

namespace CashedRepositorySample.Persistence.Repositories;

public sealed class RedisCacheVersionProvider : ICacheVersionProvider
{
    private readonly IConnectionMultiplexer _mux;
    private const string Prefix = "cache:ver:";

    public RedisCacheVersionProvider(IConnectionMultiplexer mux)
    {
        _mux = mux;
       
    }

    public async Task<long> GetVersionAsync(string entityName, CancellationToken ct = default)
    {
        var db = _mux.GetDatabase();
        var key = Prefix + entityName;
        var val = await db.StringGetAsync(key);
        if (val.HasValue && long.TryParse(val!, out var v)) return v;
        // initialize lazily to 1
        var newVal = await db.StringIncrementAsync(key);
        return newVal;
    }

    public Task<long> BumpVersionAsync(string entityName, CancellationToken ct = default)
    {
        var db = _mux.GetDatabase();
        return db.StringIncrementAsync(Prefix + entityName);
    }
}