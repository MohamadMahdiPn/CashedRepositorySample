namespace CashedRepositorySample.Application.Abstractions.Cashing;

public interface ICacheVersionProvider
{
    Task<long> GetVersionAsync(string entityName, CancellationToken ct = default);
    Task<long> BumpVersionAsync(string entityName, CancellationToken ct = default);
}