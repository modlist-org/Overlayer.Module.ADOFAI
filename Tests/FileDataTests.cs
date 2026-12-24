using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Overlayer.Module.ADOFAI.IO.File;
using Xunit;

namespace Overlayer.Module.ADOFAI.Tests;

public sealed class FileDataTests {
    private static FileData Sample() {
        var data = new FileData();
        data.Increase(0);
        data.Increase(12);
        for(int tile = 0; tile < 50; tile++) data.Reach(tile);
        data.Set("note", "a \"quoted\" 값");
        return data;
    }

    // The exact text earlier versions saved.
    private static string Expected(FileData data) => new JObject {
        ["Attempts"] = data.Attempts,
        ["TileAttempts"] = JToken.FromObject(data.TileAttempts),
        ["ReachCounts"] = JToken.FromObject(data.ReachCounts),
        ["Extra"] = data.Extra,
        ["format"] = "o5af",
        ["formatVersion"] = 1,
    }.ToString(Formatting.None);

    private static string Write(FileData data) {
        using var text = new StringWriter();
        using(var json = new JsonTextWriter(text)) data.WriteTo(json);
        return text.ToString();
    }

    [Fact]
    public void WriteTo_KeepsTheFileFormat() {
        var data = Sample();

        Assert.Equal(Expected(data), Write(data));
        Assert.Equal(Expected(data), data.Serialize().ToString(Formatting.None));
    }

    [Fact]
    public void Deserialize_ReadsBackWhatWasWritten() {
        var data = Sample();
        var read = new FileData();
        read.Deserialize(JToken.Parse(Write(data)));

        Assert.Equal(Write(data), Write(read));
    }

    [Fact]
    public void Copy_IsNotAffectedByLaterChanges() {
        var data = Sample();
        var copy = data.Copy();
        string before = Write(copy);
        data.Increase(3);
        data.Reach(7);
        data.Set("note", "changed");

        Assert.Equal(before, Write(copy));
    }
}
