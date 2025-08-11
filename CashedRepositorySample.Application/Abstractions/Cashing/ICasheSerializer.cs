namespace CashedRepositorySample.Application.Abstractions.Cashing;

public interface ICacheSerializer
{
    string Serialize<T>(T value);
    T? Deserialize<T>(string? value);
}