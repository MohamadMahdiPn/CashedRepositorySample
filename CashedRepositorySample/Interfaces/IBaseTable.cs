namespace CashedRepositorySample.Domain.Interfaces;

public interface IBaseTable
{
    Guid Id { get; set; }
    DateTime CreatedAt { get; set; }
    string? CreatedBy { get; set; }
    DateTime? UpdatedAt { get; set; }
    string? UpdatedBy { get; set; }
    bool IsDeleted { get; set; }
    byte[]? RowVersion { get; set; }
}