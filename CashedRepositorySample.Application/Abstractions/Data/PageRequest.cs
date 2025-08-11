namespace CashedRepositorySample.Application.Abstractions.Data;

public sealed record PageRequest(int Page = 1, int PageSize = 20)
{
    public int PageNormalized => Page < 1 ? 1 : Page;
    public int PageSizeNormalized => PageSize is < 1 or > 1000 ? Math.Clamp(PageSize, 1, 1000) : PageSize;
}