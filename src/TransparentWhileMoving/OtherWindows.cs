using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving;

/// <summary>移動・リサイズ中に一緒に透過する「対象以外のウィンドウ」を探す。</summary>
public static class OtherWindows
{
    // デスクトップ (壁紙) とタスクバー。透過すると画面全体の見た目が崩れる。
    private static readonly HashSet<string> ShellClasses =
        ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    /// <summary>
    /// 画面に表示されている通常のトップレベルウィンドウを返す。対象自身、最小化・非表示のもの、
    /// ツールウィンドウ、シェル、<paramref name="excludeProcessId"/> のプロセスのものは除く (0 なら除かない)。
    /// </summary>
    public static IReadOnlyList<IntPtr> Find(IntPtr target, uint excludeProcessId)
    {
        var found = new List<IntPtr>();
        EnumWindows((hwnd, _) =>
        {
            if (hwnd != target && IsCandidate(hwnd, excludeProcessId)) found.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private static bool IsCandidate(IntPtr hwnd, uint excludeProcessId)
    {
        if (!IsWindowVisible(hwnd) || IsIconic(hwnd)) return false;
        if ((GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOOLWINDOW) != 0) return false;
        // 仮想デスクトップの別画面や、表示されていない UWP アプリは「隠されている (cloaked)」
        if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        if (excludeProcessId != 0)
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == excludeProcessId) return false;
        }
        return !ShellClasses.Contains(GetClassName(hwnd));
    }
}
