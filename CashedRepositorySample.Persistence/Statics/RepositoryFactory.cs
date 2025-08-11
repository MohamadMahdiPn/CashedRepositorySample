using CashedRepositorySample.Application.Abstractions.Cashing;
using CashedRepositorySample.Application.Abstractions.Data;
using CashedRepositorySample.Persistence.Repositories;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CashedRepositorySample.Persistence.Statics;

public static class RepositoryFactory
{
    public static IRepository<T> Create<T>(IServiceProvider sp) where T : class
    {
        // Build the inner EF repo with DI (it will inject DbContext, etc.)
        var inner = ActivatorUtilities.CreateInstance<GenericRepository<T>>(sp);

        // Now let DI resolve everything the decorator needs (cache, serializer, version, options, logger…)
        var decorated = ActivatorUtilities.CreateInstance<CachingRepositoryDecorator<T>>(sp, inner);

        return decorated;
    }
}