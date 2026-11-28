using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ParsData.Infrastructure;

public static class Json
{
    static readonly JsonSerializerOptions Opts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static string Serialize(object value) => JsonSerializer.Serialize(value, Opts);

    /// <summary>jsonb нормалізує пробіли/порядок, тому порівнюємо семантично.</summary>
    public static bool Same(string a, string b)
    {
        try { return JsonNode.DeepEquals(JsonNode.Parse(a), JsonNode.Parse(b)); }
        catch { return a == b; }
    }
}
