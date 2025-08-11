using CashedRepositorySample.Application.Abstractions.Cashing;
using System.Text.Json;

namespace CashedRepositorySample.Persistence.Repositories;

public sealed class JsonCacheSerializer : ICacheSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);
    public T? Deserialize<T>(string? value) =>
        value is null ? default : JsonSerializer.Deserialize<T>(value, Options);
}