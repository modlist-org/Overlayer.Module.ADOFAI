using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Overlayer.IO.Interface;
using System.Collections.Generic;
using System.Globalization;

namespace Overlayer.Module.ADOFAI.IO.File;

public sealed class FileData : ISettingsFile {
    public const string Format = "o5af";
    public const int FormatVersion = 1;

    public int Attempts { get; set; }
    public Dictionary<int, int> TileAttempts { get; set; } = [];
    // Runs started from tile 0 that reached each tile.
    public Dictionary<int, int> ReachCounts { get; set; } = [];
    public JObject Extra { get; set; } = [];

    public int GetTileAttempts(int tile)
        => TileAttempts.TryGetValue(tile, out var count) ? count : 0;

    public int GetReachCount(int tile)
        => ReachCounts.TryGetValue(tile, out var count) ? count : 0;

    public void Reach(int tile) => ReachCounts[tile] = GetReachCount(tile) + 1;

    public T Get<T>(string key, T fallback) {
        var token = Extra[key];
        if(token == null) return fallback;
        try {
            return token.Value<T>()!;
        } catch {
            return fallback;
        }
    }

    public void Set<T>(string key, T value) {
        Extra[key] = value != null ? JToken.FromObject(value) : JValue.CreateNull();
    }

    public void Increase(int tile) {
        Attempts++;
        TileAttempts[tile] = GetTileAttempts(tile) + 1;
    }

    /// <summary>Independent copy, so it can be written on another thread while the game keeps counting.</summary>
    public FileData Copy() => new() {
        Attempts = Attempts,
        TileAttempts = new(TileAttempts),
        ReachCounts = new(ReachCounts),
        Extra = (JObject)Extra.DeepClone(),
    };

    public JToken Serialize() {
        using var writer = new JTokenWriter();
        WriteTo(writer);
        return writer.Token!;
    }

    // Written straight to text when saving: a token per tile would be megabytes of garbage on long levels.
    public void WriteTo(JsonWriter writer) {
        writer.WriteStartObject();
        writer.WritePropertyName(nameof(Attempts));
        writer.WriteValue(Attempts);
        WriteCounts(writer, nameof(TileAttempts), TileAttempts);
        WriteCounts(writer, nameof(ReachCounts), ReachCounts);
        writer.WritePropertyName(nameof(Extra));
        Extra.WriteTo(writer);
        writer.WritePropertyName("format");
        writer.WriteValue(Format);
        writer.WritePropertyName("formatVersion");
        writer.WriteValue(FormatVersion);
        writer.WriteEndObject();
    }

    private static void WriteCounts(JsonWriter writer, string name, Dictionary<int, int> counts) {
        writer.WritePropertyName(name);
        writer.WriteStartObject();
        foreach(var pair in counts) {
            writer.WritePropertyName(pair.Key.ToString(CultureInfo.InvariantCulture));
            writer.WriteValue(pair.Value);
        }
        writer.WriteEndObject();
    }

    public void Deserialize(JToken token) {
        Attempts = token[nameof(Attempts)]?.Value<int>() ?? 0;
        TileAttempts = token[nameof(TileAttempts)]?.ToObject<Dictionary<int, int>>() ?? [];
        ReachCounts = token[nameof(ReachCounts)]?.ToObject<Dictionary<int, int>>() ?? [];
        Extra = token[nameof(Extra)] as JObject ?? [];
    }
}
