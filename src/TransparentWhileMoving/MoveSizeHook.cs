using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving;

/// <summary>
/// 全ウィンドウの移動・リサイズの開始/終了を通知する。
/// 生成したスレッドでメッセージループが回っている必要がある (WinForms の UI スレッドで生成する)。
/// </summary>
public sealed class MoveSizeHook : IDisposable
{
    private readonly WinEventDelegate _callback; // GC に回収されないようフィールドで保持
    private IntPtr _hook;

    public event Action<IntPtr>? Started;
    public event Action<IntPtr>? Ended;

    public MoveSizeHook()
    {
        _callback = OnWinEvent;
        _hook = SetWinEventHook(
            EVENT_SYSTEM_MOVESIZESTART, EVENT_SYSTEM_MOVESIZEEND, IntPtr.Zero, _callback,
            0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("ウィンドウ移動の監視を開始できませんでした。");
    }

    internal void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint idEventThread, uint dwmsEventTime)
    {
        if (idObject != OBJID_WINDOW || hwnd == IntPtr.Zero) return;
        try
        {
            if (eventType == EVENT_SYSTEM_MOVESIZESTART) Started?.Invoke(hwnd);
            else if (eventType == EVENT_SYSTEM_MOVESIZEEND) Ended?.Invoke(hwnd);
        }
        catch (Exception ex)
        {
            // ネイティブから呼ばれるため、例外を外に出すとプロセスが即終了する
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    public void Dispose()
    {
        if (_hook == IntPtr.Zero) return;
        UnhookWinEvent(_hook);
        _hook = IntPtr.Zero;
    }
}
