using CashedRepositorySample.Domain.Entities;
using CashedRepositorySample.Domain.Interfaces;
using CashedRepositorySample.Persistence.Statics;
using Microsoft.EntityFrameworkCore;

namespace CashedRepositorySample.Persistence.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options):DbContext(options)
{
    public DbSet<Books> Books { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.ApplyGlobalFilter<IBaseTable>(e=>!e.IsDeleted);
        
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IBaseTable).IsAssignableFrom(entityType.ClrType) &&
                entityType.FindProperty(nameof(IBaseTable.RowVersion)) is { } p)
            {
                p.IsConcurrencyToken = true;
            }
        }

    }
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var nowTime = DateTime.Now;

        foreach (var entry in ChangeTracker.Entries<IBaseTable>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.CurrentValues[nameof(IBaseTable.CreatedAt)] = nowTime;
                    entry.CurrentValues[nameof(IBaseTable.IsDeleted)] = false;
                    
                    break;

                case EntityState.Modified:
                    entry.CurrentValues[nameof(IBaseTable.UpdatedAt)] = nowTime;
                    // If you have user context, set UpdatedBy here
                    break;

                case EntityState.Deleted:
                    // Soft delete: convert to update, set IsDeleted + UpdatedAt
                    entry.State = EntityState.Modified;
                    entry.CurrentValues[nameof(IBaseTable.IsDeleted)] = true;
                    entry.CurrentValues[nameof(IBaseTable.UpdatedAt)] = nowTime;
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}