using System.Linq.Expressions;

namespace CashedRepositorySample.Application.Abstractions.Data;

public interface IUnitOfWork
{
    /// <summary>
    /// Persists changes to the database.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}