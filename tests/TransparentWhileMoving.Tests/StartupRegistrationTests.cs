using Microsoft.Win32;

namespace TransparentWhileMoving.Tests;

public sealed class StartupRegistrationTests : IDisposable
{
    private const string RootKey = @"Software\TransparentWhileMovingTests";
    private readonly string _runKey = $@"{RootKey}\{Guid.NewGuid():N}\Run";
    private const string ValueName = "TransparentWhileMoving";

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(RootKey, throwOnMissingSubKey: false);

    private StartupRegistration Create(string exe) => new(_runKey, ValueName, exe);

    private object? ReadValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_runKey);
        return key?.GetValue(ValueName);
    }

    [Fact]
    public void Enable_WritesQuotedExePath()
    {
        var reg = Create(@"C:\x\a.exe");
        reg.Enable();
        Assert.Equal("\"C:\\x\\a.exe\"", ReadValue());
        Assert.True(reg.IsEnabled);
    }

    [Fact]
    public void Disable_RemovesValue()
    {
        var reg = Create(@"C:\x\a.exe");
        reg.Disable(); // 未登録でも例外なし
        reg.Enable();
        reg.Disable();
        Assert.Null(ReadValue());
        Assert.False(reg.IsEnabled);
    }

    [Fact]
    public void RefreshPathIfEnabled_UpdatesStalePath()
    {
        Create(@"C:\old\a.exe").Enable();
        Create(@"C:\new\a.exe").RefreshPathIfEnabled();
        Assert.Equal("\"C:\\new\\a.exe\"", ReadValue());
    }

    [Fact]
    public void RefreshPathIfEnabled_WhenDisabled_DoesNothing()
    {
        Create(@"C:\new\a.exe").RefreshPathIfEnabled();
        Assert.Null(ReadValue());
    }
}
