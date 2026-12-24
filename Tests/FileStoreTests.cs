using Overlayer.Module.ADOFAI.IO.File;
using Xunit;

namespace Overlayer.Module.ADOFAI.Tests;

public sealed class FileStoreTests : IDisposable {
    private readonly string root = Directory.CreateTempSubdirectory("overlayer_filestore_").FullName;
    private string level;

    public FileStoreTests() => GameAccessTests.EnsureGame();

    public void Dispose() => Directory.Delete(root, true);

    private string Level(string name) => Path.Combine(Directory.CreateDirectory(Path.Combine(root, name)).FullName, "main.adofai");

    private FileStore NewStore() => new(() => level);

    private int SavedAttempts(string path) {
        level = path;
        var store = NewStore();
        store.Load();
        return store.Data.Attempts;
    }

    private void Play(FileStore store) {
        store.EnsureLoaded();
        store.Data.Increase(0);
        store.Save();
        store.Flush();
    }

    [Fact]
    public void Playing_AfterTheLevelChangedUnseen_KeepsBothRecords() {
        string a = Level("a"), b = Level("b");
        var store = NewStore();
        level = b;
        for(int i = 0; i < 5; i++) Play(store);
        level = a;
        Play(store);
        level = b;
        Play(store);

        Assert.Equal(1, SavedAttempts(a));
        Assert.Equal(6, SavedAttempts(b));
    }

    [Fact]
    public void Playing_WithoutALoadFirst_ContinuesTheExistingRecord() {
        level = Level("a");
        Play(NewStore());
        Play(NewStore());

        Assert.Equal(2, SavedAttempts(level));
    }

    [Fact]
    public void Save_AfterTheLevelChanged_WritesNothing() {
        string a = Level("a"), b = Level("b");
        level = a;
        var store = NewStore();
        Play(store);
        level = b;
        store.Save();
        store.Flush();

        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(b)));
    }

    [Fact]
    public void UnsavedEditorLevel_StartsEmptyAndSavesNowhere() {
        level = Level("a");
        var store = NewStore();
        Play(store);
        level = null;
        Play(store);

        Assert.Equal(1, store.Data.Attempts);
    }
}
