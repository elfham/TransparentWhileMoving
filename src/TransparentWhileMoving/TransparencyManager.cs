using static TransparentWhileMoving.NativeMethods;

namespace TransparentWhileMoving;

/// <summary>
/// ウィンドウを一時的に半透明にし、元の状態を覚えておいて戻す。
/// 1 回の移動・リサイズ (対象ウィンドウと、一緒に透過する他のウィンドウ) をまとめて扱い、
/// 対象の終了通知でまとめて元に戻す。
/// </summary>
public sealed class TransparencyManager
{
    private sealed record SavedState(IntPtr ExStyle, bool WasLayered, uint Key, byte Alpha, uint Flags);

    private readonly Dictionary<IntPtr, SavedState> _saved = [];
    private IntPtr _target;
    // RestoreAll のたびに進む。透過の途中で終了通知が割り込んだことを検出するのに使う。
    private int _session;

    public bool IsTransparent(IntPtr hwnd) => _saved.ContainsKey(hwnd);

    public void Begin(IntPtr hwnd, int opacityPercent) => Begin(hwnd, opacityPercent, [], 0);

    /// <summary>
    /// <paramref name="hwnd"/> を <paramref name="opacityPercent"/> に、
    /// <paramref name="others"/> を <paramref name="othersOpacityPercent"/> に透過する。
    /// </summary>
    public void Begin(IntPtr hwnd, int opacityPercent, IReadOnlyCollection<IntPtr> others, int othersOpacityPercent)
    {
        if (!IsWindow(hwnd)) return;

        // マウスでの移動・リサイズは同時に 1 つだけ。終了通知が来なかった前回の分は戻しておく。
        if (hwnd != _target) RestoreAll();
        _target = hwnd;
        var session = _session;

        Apply(hwnd, opacityPercent, session);
        foreach (var other in others)
        {
            if (_session != session) return;
            if (other != hwnd) Apply(other, othersOpacityPercent, session);
        }
    }

    private void Apply(IntPtr hwnd, int opacityPercent, int session)
    {
        if (!IsWindow(hwnd)) return;

        if (!_saved.TryGetValue(hwnd, out var state))
        {
            var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
            var wasLayered = (exStyle.ToInt64() & WS_EX_LAYERED) != 0;
            uint key = 0, flags = 0;
            byte alpha = 255;
            // UpdateLayeredWindow で描画するウィンドウは属性を取得できない。触ると表示が壊れるので対象外。
            if (wasLayered && !GetLayeredWindowAttributes(hwnd, out key, out alpha, out flags)) return;

            state = new SavedState(exStyle, wasLayered, key, alpha, flags);
            _saved[hwnd] = state;
            if (!wasLayered)
                SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(exStyle.ToInt64() | WS_EX_LAYERED));
        }

        // SetWindowLongPtr の応答待ちの間に終了通知が届くと End が割り込み、まだ付いていない
        // WS_EX_LAYERED を戻した後でこちらが付けてしまう。割り込まれていたら改めて元に戻す。
        if (_session != session)
        {
            Restore(hwnd, state);
            return;
        }

        SetLayeredWindowAttributes(hwnd, state.Key, ToAlpha(opacityPercent), state.Flags | LWA_ALPHA);
    }

    /// <summary>移動・リサイズの終了。対象ウィンドウのときだけ、一緒に透過したものもまとめて戻す。</summary>
    public void End(IntPtr hwnd)
    {
        if (hwnd == _target) RestoreAll();
    }

    public void RestoreAll()
    {
        _session++;
        _target = IntPtr.Zero;
        // Restore 中にメッセージが処理されて再入しても同じウィンドウを二重に戻さないよう、1 つずつ外してから戻す
        foreach (var hwnd in _saved.Keys.ToList())
        {
            if (_saved.Remove(hwnd, out var state)) Restore(hwnd, state);
        }
    }

    private static void Restore(IntPtr hwnd, SavedState state)
    {
        if (!IsWindow(hwnd)) return;

        if (state.WasLayered)
        {
            SetLayeredWindowAttributes(hwnd, state.Key, state.Alpha, state.Flags);
        }
        else
        {
            SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA);
            // ドラッグ中にアプリが変えた他のビットは残し、付けた WS_EX_LAYERED だけ外す
            var current = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(current & ~WS_EX_LAYERED));
            RedrawWindow(hwnd, IntPtr.Zero, IntPtr.Zero, RDW_ERASE | RDW_INVALIDATE | RDW_FRAME | RDW_ALLCHILDREN);
        }
    }

    private static byte ToAlpha(int opacityPercent) =>
        (byte)Math.Round(Math.Clamp(opacityPercent, 0, 100) * 255 / 100.0);
}
