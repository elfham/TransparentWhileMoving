using static TransparentMoving.NativeMethods;

namespace TransparentMoving;

/// <summary>ウィンドウを一時的に半透明にし、元の状態を覚えておいて戻す。</summary>
public sealed class TransparencyManager
{
    private sealed record SavedState(IntPtr ExStyle, bool WasLayered, uint Key, byte Alpha, uint Flags);

    private readonly Dictionary<IntPtr, SavedState> _saved = [];

    public bool IsTransparent(IntPtr hwnd) => _saved.ContainsKey(hwnd);

    public void Begin(IntPtr hwnd, int opacityPercent)
    {
        if (!IsWindow(hwnd)) return;

        // マウスでの移動・リサイズは同時に 1 つだけ。終了通知が来なかった他のウィンドウは戻しておく。
        foreach (var other in _saved.Keys.Where(k => k != hwnd).ToList()) End(other);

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
        // WS_EX_LAYERED を戻した後でこちらが付けてしまう。記録が消えていたら改めて元に戻す。
        if (!_saved.ContainsKey(hwnd))
        {
            Restore(hwnd, state);
            return;
        }

        SetLayeredWindowAttributes(hwnd, state.Key, ToAlpha(opacityPercent), state.Flags | LWA_ALPHA);
    }

    public void End(IntPtr hwnd)
    {
        if (!_saved.Remove(hwnd, out var state)) return;
        Restore(hwnd, state);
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

    public void RestoreAll()
    {
        foreach (var hwnd in _saved.Keys.ToList()) End(hwnd);
    }

    private static byte ToAlpha(int opacityPercent) =>
        (byte)Math.Round(Math.Clamp(opacityPercent, 0, 100) * 255 / 100.0);
}
