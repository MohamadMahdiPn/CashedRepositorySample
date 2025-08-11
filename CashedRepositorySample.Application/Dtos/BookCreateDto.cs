using CashedRepositorySample.Domain.Interfaces;

namespace CashedRepositorySample.Application.Dtos;

public sealed class BookCreateDto
{
    public string BookName { get; set; } = default!;
    public int PageCount { get; set; } = default!;
}

public sealed class BookUpdateDto
{
    public string BookName { get; set; } = default!;
    public int PageCount { get; set; } = default!;
}

