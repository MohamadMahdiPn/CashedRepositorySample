namespace CashedRepositorySample.Persistence.Statics;

public sealed class CacheSettings
{
    public int AbsoluteMinutes { get; set; } = 10;
    public int SlidingMinutes { get; set; } = 2;
}