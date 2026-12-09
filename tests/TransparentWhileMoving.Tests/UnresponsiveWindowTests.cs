using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving.Tests;

/// <summary>応答しないアプリのウィンドウを相手にしても、このアプリが固まらないこと。</summary>
public sealed class UnresponsiveWindowTests : IDisposable
{
    private static readonly TimeSpan Quick = TimeSpan.FromSeconds(2);
    private readonly BlockableWindow _window = new();
    private readonly TransparencyManager _manager = new();

    public void Dispose() => _window.Dispose();

    private static long ExStyle(IntPtr hwnd) => GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();

    private static async Task<bool> CompletesQuickly(Action action)
    {
        var task = Task.Run(action);
        return await Task.WhenAny(task, Task.Delay(Quick)) == task;
    }

    // 別スレッド・別プロセスのウィンドウへの SetWindowLongPtr(GWL_EXSTYLE) は相手の応答を待たない
    // (2026-11-22 に実測: 応答なしの別プロセスのウィンドウに対して 4ms で完了)。
    // その前提が崩れる変更 (応答を待つ API への置き換えなど) をしたときに気付けるようにするテスト。

    [Fact]
    public async Task Begin_UnresponsiveWindow_ReturnsQuicklyAndApplies()
    {
        var hwnd = _window.Handle;
        _window.Block();

        Assert.True(await CompletesQuickly(() => _manager.Begin(hwnd, 50)), "Begin が応答しないウィンドウを待ち続けた");
        Assert.True(_manager.IsTransparent(hwnd));
        Assert.True((ExStyle(hwnd) & WS_EX_LAYERED) != 0);
    }

    [Fact]
    public async Task End_UnresponsiveWindow_ReturnsQuicklyAndRestores()
    {
        var hwnd = _window.Handle;
        var original = ExStyle(hwnd);
        _manager.Begin(hwnd, 50);
        _window.Block();

        Assert.True(await CompletesQuickly(() => _manager.End(hwnd)), "End が応答しないウィンドウを待ち続けた");
        Assert.Equal(original, ExStyle(hwnd));
        Assert.False(_manager.IsTransparent(hwnd));
    }

    /// <summary>別スレッドで動き、任意のタイミングでメッセージ処理を止められるウィンドウ。</summary>
    private sealed class BlockableWindow : IDisposable
    {
        private readonly ManualResetEventSlim _gate = new(true);
        private readonly ManualResetEventSlim _ready = new(false);
        private readonly Thread _thread;
        private Form? _form;

        public IntPtr Handle { get; private set; }

        public BlockableWindow()
        {
            _thread = new Thread(() =>
            {
                _form = new Form { ShowInTaskbar = false };
                Handle = _form.Handle;
                _ready.Set();
                Application.Run();
            }) { IsBackground = true };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
            _ready.Wait();
        }

        /// <summary>ウィンドウのスレッドを止める (応答なしの状態にする)。</summary>
        public void Block()
        {
            _gate.Reset();
            var blocked = new ManualResetEventSlim(false);
            _form!.BeginInvoke(() => { blocked.Set(); _gate.Wait(); });
            blocked.Wait();
        }

        public void Release() => _gate.Set();

        public void Dispose()
        {
            _gate.Set();
            _form!.Invoke(() => { _form.Dispose(); Application.ExitThread(); });
            _thread.Join(Quick);
        }
    }
}
