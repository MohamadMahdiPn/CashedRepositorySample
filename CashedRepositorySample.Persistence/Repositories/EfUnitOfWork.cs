using CashedRepositorySample.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace CashedRepositorySample.Persistence.Repositories;

public class EfUnitOfWork : IUnitOfWork
{
    private readonly DbContext _dbContext;
    public EfUnitOfWork(DbContext dbContext) => _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _dbContext.SaveChangesAsync(cancellationToken);
}