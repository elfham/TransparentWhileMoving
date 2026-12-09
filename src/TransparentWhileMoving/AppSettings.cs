namespace TransparentWhileMoving;

/// <summary>
/// アプリの設定。不透明度はパーセント (MinOpacity〜MaxOpacity)。
/// Others* は移動・リサイズ中に、対象以外のウィンドウも透過するかどうかとその不透明度。
/// </summary>
public sealed record AppSettings(
    int OpacityPercent = 50,
    bool Enabled = true,
    bool OthersEnabled = false,
    int OthersOpacityPercent = 50)
{
    public const int MinOpacity = 20;
    public const int MaxOpacity = 90;

    public AppSettings Normalize() =>
        this with
        {
            OpacityPercent = Math.Clamp(OpacityPercent, MinOpacity, MaxOpacity),
            OthersOpacityPercent = Math.Clamp(OthersOpacityPercent, MinOpacity, MaxOpacity),
        };
}
