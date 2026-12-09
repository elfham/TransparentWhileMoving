namespace TransparentWhileMoving;

/// <summary>
/// 想定外の例外で落ちるとき、透過中のウィンドウを半透明のまま残さないようにする。
/// </summary>
public sealed class CrashRecovery(Action restoreWindows, Action<Exception> report, Action exit)
{
    /// <summary>UI スレッドの例外。ウィンドウを戻し、知らせてから終了する。</summary>
    public void OnThreadException(object? sender, ThreadExceptionEventArgs e)
    {
        RestoreSafely();
        try
        {
            report(e.Exception);
        }
        finally
        {
            exit();
        }
    }

    /// <summary>それ以外のスレッドの例外。プロセスは終了するので、ウィンドウを戻すことだけ試みる。</summary>
    public void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e) => RestoreSafely();

    private void RestoreSafely()
    {
        try
        {
            restoreWindows();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
