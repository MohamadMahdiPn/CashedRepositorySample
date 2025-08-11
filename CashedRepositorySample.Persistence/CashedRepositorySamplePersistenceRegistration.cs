using CashedRepositorySample.Application.Abstractions.Cashing;
using CashedRepositorySample.Application.Abstractions.Data;
using CashedRepositorySample.Persistence.Data;
using CashedRepositorySample.Persistence.Repositories;
using CashedRepositorySample.Persistence.Statics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;




namespace CashedRepositorySample.Persistence;


public static class CashedRepositorySamplePersistenceRegistration
{
    public static IServiceCollection ConfigurePersistenceRegistration(
           this IServiceCollection services,
           IConfiguration configuration,
           bool isDevelopment = false)
    {
        // DbContext
        services.AddDbContext<ApplicationDbContext>(opt =>
        {
            opt.UseSqlServer(configuration.GetConnectionString("Default")!,
                    sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
               .EnableDetailedErrors(isDevelopment)
               .EnableSensitiveDataLogging(isDevelopment)
               .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        // Only needed if your repos/UoW accept DbContext instead of ApplicationDbContext
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        // Redis (IDistributedCache)
        services.AddStackExchangeRedisCache(o =>
        {
            o.ConfigurationOptions = new StackExchange.Redis.ConfigurationOptions
            {
                EndPoints = { configuration.GetConnectionString("Redis")! }, // e.g. "localhost:6379"
                DefaultDatabase = 0, // set the DB you’re inspecting
            };
            o.InstanceName = "app:";
        });

        // Multiplexer for version provider
        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(configuration.GetConnectionString("Redis")!));

        // Cache settings + infra
        services.AddOptions<CacheSettings>()
                .Bind(configuration.GetSection("Cache"))
                .ValidateOnStart();

        services.AddSingleton<ICacheSerializer, JsonCacheSerializer>();
        services.AddSingleton<ICacheVersionProvider, RedisCacheVersionProvider>();

        // ---------- OPEN GENERIC registrations (must be BEFORE Decorate) ----------
        services.AddScoped(typeof(IReadRepository<>), typeof(GenericRepository<>));
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        // ---------- Decorate IRepository<> with caching ----------
        // Use fully-qualified types to be 100% sure we’re decorating the same interface
        services.TryDecorate(
            typeof(CashedRepositorySample.Application.Abstractions.Data.IRepository<>),
            typeof(CashedRepositorySample.Persistence.Repositories.CachingRepositoryDecorator<>));

        return services;
    }
}
