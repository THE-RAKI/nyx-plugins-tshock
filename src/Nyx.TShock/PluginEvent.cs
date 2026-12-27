using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nyx.TShock;

// Item is the game's own name for an item or a boss, and Name the one players see.
public sealed record PluginEvent(string Event)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    [JsonPropertyOrder(-1)]
    public int V => 1;

    public string? Player { get; init; }

    public string? Account { get; init; }

    public string? Detail { get; init; }

    public string? Item { get; init; }

    public string? Name { get; init; }

    public int? Count { get; init; }

    public string Line(string countTag) => $"nyx {countTag} event {JsonSerializer.Serialize(this, Json)}";
}
