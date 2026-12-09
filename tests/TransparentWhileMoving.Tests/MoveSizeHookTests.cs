using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving.Tests;

public sealed class MoveSizeHookTests
{
    [Fact]
    public void HandlerException_DoesNotEscapeCallback()
    {
        // コールバックはネイティブから呼ばれる。例外が漏れるとプロセスが即終了し、ウィンドウが半透明のまま残る
        using var hook = new MoveSizeHook();
        hook.Started += _ => throw new InvalidOperationException("boom");
        var ex = Record.Exception(() =>
            hook.OnWinEvent(IntPtr.Zero, EVENT_SYSTEM_MOVESIZESTART, new IntPtr(1), OBJID_WINDOW, 0, 0, 0));
        Assert.Null(ex);
    }
}
