namespace TransparentMoving;

/// <summary>アプリの設定。不透明度はパーセント (MinOpacity〜MaxOpacity)。</summary>
public sealed record AppSettings(int OpacityPercent = 50, bool Enabled = true)
{
    public const int MinOpacity = 20;
    public const int MaxOpacity = 90;

    public AppSettings Normalize() =>
        this with { OpacityPercent = Math.Clamp(OpacityPercent, MinOpacity, MaxOpacity) };
}
