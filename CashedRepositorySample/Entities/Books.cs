using CashedRepositorySample.Domain.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace CashedRepositorySample.Domain.Entities;

public class Books:IBaseTable
{
    [Key]
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    [Timestamp]
    public byte[]? RowVersion { get; set; }


    public string BookName { get; set; }
    public int PageCount { get; set; }
}