namespace TransparentWhileMoving.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "TransparentWhileMovingTests", Guid.NewGuid().ToString("N"));

    public SettingsStoreTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string FilePath => Path.Combine(_dir, "settings.json");

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var s = new SettingsStore(FilePath).Load();
        Assert.Equal(50, s.OpacityPercent);
        Assert.True(s.Enabled);
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var store = new SettingsStore(FilePath);
        store.Save(new AppSettings(70, false));
        Assert.Equal(new AppSettings(70, false), store.Load());
    }

    [Fact]
    public void Load_CorruptJson_ReturnsDefaults()
    {
        File.WriteAllText(FilePath, "{not json");
        Assert.Equal(new AppSettings(), new SettingsStore(FilePath).Load());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public void Load_EmptyOrNullJson_ReturnsDefaults(string content)
    {
        File.WriteAllText(FilePath, content);
        Assert.Equal(new AppSettings(), new SettingsStore(FilePath).Load());
    }

    [Theory]
    [InlineData(5, 20)]
    [InlineData(150, 90)]
    public void Load_OutOfRange_Clamps(int stored, int expected)
    {
        File.WriteAllText(FilePath, $$"""{"OpacityPercent":{{stored}}}""");
        Assert.Equal(expected, new SettingsStore(FilePath).Load().OpacityPercent);
    }

    [Fact]
    public void Load_MissingFile_OthersDisabledByDefault()
    {
        var s = new SettingsStore(FilePath).Load();
        Assert.False(s.OthersEnabled);
        Assert.Equal(50, s.OthersOpacityPercent);
    }

    [Fact]
    public void Load_FileFromOlderVersion_UsesDefaultsForOthers()
    {
        File.WriteAllText(FilePath, """{"OpacityPercent":70,"Enabled":true}""");
        var s = new SettingsStore(FilePath).Load();
        Assert.Equal(70, s.OpacityPercent);
        Assert.False(s.OthersEnabled);
        Assert.Equal(50, s.OthersOpacityPercent);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsOthers()
    {
        var store = new SettingsStore(FilePath);
        var settings = new AppSettings(70, true, OthersEnabled: true, OthersOpacityPercent: 30);
        store.Save(settings);
        Assert.Equal(settings, store.Load());
    }

    [Theory]
    [InlineData(5, 20)]
    [InlineData(150, 90)]
    public void Load_OthersOutOfRange_Clamps(int stored, int expected)
    {
        File.WriteAllText(FilePath, $$"""{"OthersOpacityPercent":{{stored}}}""");
        Assert.Equal(expected, new SettingsStore(FilePath).Load().OthersOpacityPercent);
    }

    [Fact]
    public void Save_CreatesDirectory()
    {
        var path = Path.Combine(_dir, "sub", "settings.json");
        new SettingsStore(path).Save(new AppSettings(30));
        Assert.Equal(30, new SettingsStore(path).Load().OpacityPercent);
    }
}
