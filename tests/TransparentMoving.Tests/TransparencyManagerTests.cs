using static TransparentMoving.NativeMethods;

namespace TransparentMoving.Tests;

public sealed class TransparencyManagerTests : IDisposable
{
    private readonly List<Form> _forms = [];
    private readonly TransparencyManager _manager = new();

    public void Dispose()
    {
        foreach (var f in _forms) f.Dispose();
    }

    private IntPtr NewWindow()
    {
        var form = new Form { ShowInTaskbar = false };
        _forms.Add(form);
        return form.Handle; // ハンドルを生成 (表示は不要)
    }

    private static long ExStyle(IntPtr hwnd) => GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();

    private static byte Alpha(IntPtr hwnd)
    {
        Assert.True(GetLayeredWindowAttributes(hwnd, out _, out var alpha, out var flags));
        Assert.True((flags & LWA_ALPHA) != 0);
        return alpha;
    }

    [Fact]
    public void Begin_SetsLayeredAndAlpha()
    {
        var hwnd = NewWindow();
        _manager.Begin(hwnd, 50);
        Assert.True((ExStyle(hwnd) & WS_EX_LAYERED) != 0);
        Assert.Equal(128, Alpha(hwnd));
        Assert.True(_manager.IsTransparent(hwnd));
    }

    [Fact]
    public void End_RestoresOriginalExStyle()
    {
        var hwnd = NewWindow();
        var original = ExStyle(hwnd);
        Assert.True((original & WS_EX_LAYERED) == 0);
        _manager.Begin(hwnd, 50);
        _manager.End(hwnd);
        Assert.Equal(original, ExStyle(hwnd));
        Assert.False(_manager.IsTransparent(hwnd));
    }

    [Fact]
    public void End_RestoresPreexistingAlpha()
    {
        var hwnd = NewWindow();
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(ExStyle(hwnd) | WS_EX_LAYERED));
        SetLayeredWindowAttributes(hwnd, 0, 200, LWA_ALPHA);
        _manager.Begin(hwnd, 50);
        _manager.End(hwnd);
        Assert.True((ExStyle(hwnd) & WS_EX_LAYERED) != 0);
        Assert.Equal(200, Alpha(hwnd));
    }

    [Fact]
    public void Begin_LayeredWithoutAttributes_IsSkipped()
    {
        // UpdateLayeredWindow 方式のウィンドウ相当: WS_EX_LAYERED だが属性未設定
        var hwnd = NewWindow();
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(ExStyle(hwnd) | WS_EX_LAYERED));
        _manager.Begin(hwnd, 50);
        Assert.False(_manager.IsTransparent(hwnd));
        Assert.False(GetLayeredWindowAttributes(hwnd, out _, out _, out _));
    }

    [Fact]
    public void End_WithoutBegin_IsNoOp()
    {
        var hwnd = NewWindow();
        var original = ExStyle(hwnd);
        _manager.End(hwnd);
        Assert.Equal(original, ExStyle(hwnd));
    }

    [Fact]
    public void End_OnDestroyedWindow_DoesNotThrow()
    {
        var hwnd = NewWindow();
        _manager.Begin(hwnd, 50);
        _forms[0].Dispose();
        _manager.End(hwnd);
        Assert.False(_manager.IsTransparent(hwnd));
    }

    [Fact]
    public void Begin_Twice_KeepsFirstSavedState()
    {
        var hwnd = NewWindow();
        var original = ExStyle(hwnd);
        _manager.Begin(hwnd, 50);
        _manager.Begin(hwnd, 30);
        _manager.End(hwnd);
        Assert.Equal(original, ExStyle(hwnd));
    }

    [Fact]
    public void RestoreAll_RestoresEveryTrackedWindow()
    {
        var a = NewWindow();
        var b = NewWindow();
        var originalA = ExStyle(a);
        var originalB = ExStyle(b);
        _manager.Begin(a, 50);
        _manager.Begin(b, 50);
        _manager.RestoreAll();
        Assert.Equal(originalA, ExStyle(a));
        Assert.Equal(originalB, ExStyle(b));
        Assert.False(_manager.IsTransparent(a));
        Assert.False(_manager.IsTransparent(b));
    }
}
