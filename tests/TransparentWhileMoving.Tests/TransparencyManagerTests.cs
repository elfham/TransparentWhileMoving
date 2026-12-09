using System.Runtime.InteropServices;
using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving.Tests;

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
    public void RestoreAll_RestoresTrackedWindow()
    {
        var a = NewWindow();
        var originalA = ExStyle(a);
        _manager.Begin(a, 50);
        _manager.RestoreAll();
        Assert.Equal(originalA, ExStyle(a));
        Assert.False(_manager.IsTransparent(a));
    }

    [Fact]
    public void Begin_OtherWindow_RestoresPreviouslyTracked()
    {
        // 終了通知が来なかったウィンドウ a が半透明のまま残らない (マウス操作は同時に 1 つだけ)
        var a = NewWindow();
        var b = NewWindow();
        var originalA = ExStyle(a);
        _manager.Begin(a, 50);
        _manager.Begin(b, 50);
        Assert.Equal(originalA, ExStyle(a));
        Assert.False(_manager.IsTransparent(a));
        Assert.True(_manager.IsTransparent(b));
    }

    [Fact]
    public void Begin_WithOthers_AppliesSeparateOpacity()
    {
        var target = NewWindow();
        var a = NewWindow();
        var b = NewWindow();
        _manager.Begin(target, 50, [a, b], 30);
        Assert.Equal(128, Alpha(target));
        Assert.Equal(76, Alpha(a)); // 76.5 は偶数丸め
        Assert.Equal(76, Alpha(b));
        Assert.True(_manager.IsTransparent(a));
        Assert.True(_manager.IsTransparent(b));
    }

    [Fact]
    public void Begin_OthersContainTarget_TargetKeepsItsOwnOpacity()
    {
        var target = NewWindow();
        _manager.Begin(target, 50, [target], 30);
        Assert.Equal(128, Alpha(target));
    }

    [Fact]
    public void End_Target_RestoresOthersToo()
    {
        var target = NewWindow();
        var a = NewWindow();
        var originalA = ExStyle(a);
        _manager.Begin(target, 50, [a], 30);
        _manager.End(target);
        Assert.Equal(originalA, ExStyle(a));
        Assert.False(_manager.IsTransparent(a));
        Assert.False(_manager.IsTransparent(target));
    }

    [Fact]
    public void End_OtherWindow_DoesNotEndTheMove()
    {
        // 終了通知は移動対象のものだけが意味を持つ
        var target = NewWindow();
        var a = NewWindow();
        _manager.Begin(target, 50, [a], 30);
        _manager.End(a);
        Assert.True(_manager.IsTransparent(target));
        Assert.True(_manager.IsTransparent(a));
    }

    [Fact]
    public void Begin_NewTarget_RestoresPreviousOthers()
    {
        var first = NewWindow();
        var a = NewWindow();
        var second = NewWindow();
        var originalA = ExStyle(a);
        _manager.Begin(first, 50, [a], 30);
        _manager.Begin(second, 50);
        Assert.Equal(originalA, ExStyle(a));
        Assert.False(_manager.IsTransparent(a));
        Assert.False(_manager.IsTransparent(first));
        Assert.True(_manager.IsTransparent(second));
    }

    [Fact]
    public void Begin_NewTargetThatWasAnOther_GetsTargetOpacity()
    {
        var first = NewWindow();
        var a = NewWindow();
        var originalA = ExStyle(a);
        _manager.Begin(first, 50, [a], 30);
        _manager.Begin(a, 60, [first], 30);
        Assert.Equal(153, Alpha(a));
        _manager.End(a);
        Assert.Equal(originalA, ExStyle(a));
    }

    [Fact]
    public void Begin_EndArrivingWhileApplyingOthers_LeavesAllOpaque()
    {
        // 他のウィンドウに透過を付けている途中で終了通知が割り込むケース
        var target = NewWindow();
        var form = new StyleChangingForm();
        _forms.Add(form);
        var a = form.Handle;
        var later = NewWindow();
        var originalA = ExStyle(a);
        var originalLater = ExStyle(later);
        form.OnStyleChanging = () => _manager.End(target);

        _manager.Begin(target, 50, [a, later], 30);

        Assert.False(_manager.IsTransparent(target));
        Assert.False(_manager.IsTransparent(a));
        Assert.False(_manager.IsTransparent(later));
        Assert.Equal(originalA, ExStyle(a));
        Assert.Equal(originalLater, ExStyle(later));
    }

    [Fact]
    public void RestoreAll_RestoresOthers()
    {
        var target = NewWindow();
        var a = NewWindow();
        var originalA = ExStyle(a);
        _manager.Begin(target, 50, [a], 30);
        _manager.RestoreAll();
        Assert.Equal(originalA, ExStyle(a));
        Assert.False(_manager.IsTransparent(a));
    }

    [Fact]
    public void End_PreservesStyleBitsChangedDuringDrag()
    {
        const long WS_EX_TOOLWINDOW = 0x80;
        var hwnd = NewWindow();
        _manager.Begin(hwnd, 50);
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(ExStyle(hwnd) | WS_EX_TOOLWINDOW));
        _manager.End(hwnd);
        Assert.True((ExStyle(hwnd) & WS_EX_TOOLWINDOW) != 0);
        Assert.True((ExStyle(hwnd) & WS_EX_LAYERED) == 0);
    }

    [Fact]
    public void End_InvalidatesWindowForRepaint()
    {
        var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) };
        _forms.Add(form);
        form.Show();
        var hwnd = form.Handle;
        _manager.Begin(hwnd, 50);
        form.Update(); // 保留中の再描画を済ませる
        Assert.False(GetUpdateRect(hwnd, IntPtr.Zero, false));
        _manager.End(hwnd);
        Assert.True(GetUpdateRect(hwnd, IntPtr.Zero, false));
    }

    [Fact]
    public void Begin_EndArrivingDuringStyleChange_LeavesWindowOpaque()
    {
        // スタイル変更の応答待ちの間に終了通知が届き、End が割り込むケース (ごく短いクリック)
        var form = new StyleChangingForm();
        _forms.Add(form);
        var hwnd = form.Handle;
        var original = ExStyle(hwnd);
        form.OnStyleChanging = () => _manager.End(hwnd);

        _manager.Begin(hwnd, 50);

        Assert.False(_manager.IsTransparent(hwnd));
        Assert.Equal(original, ExStyle(hwnd));
    }

    /// <summary>WM_STYLECHANGING を受けたときに 1 回だけ処理を差し込めるフォーム。</summary>
    private sealed class StyleChangingForm : Form
    {
        private const int WM_STYLECHANGING = 0x007C;
        public Action? OnStyleChanging;

        public StyleChangingForm() => ShowInTaskbar = false;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_STYLECHANGING && OnStyleChanging is { } action)
            {
                OnStyleChanging = null;
                action();
            }
            base.WndProc(ref m);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetUpdateRect(IntPtr hWnd, IntPtr lpRect, [MarshalAs(UnmanagedType.Bool)] bool bErase);
}
