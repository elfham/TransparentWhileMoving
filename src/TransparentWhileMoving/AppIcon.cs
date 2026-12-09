namespace TransparentWhileMoving;

/// <summary>埋め込みリソースの app.ico から、指定サイズのアイコンを読み込む。</summary>
public static class AppIcon
{
    private const string ResourceName = "TransparentWhileMoving.app.ico";

    public static Icon Load(Size size)
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"リソース {ResourceName} が見つかりません。");
        return new Icon(stream, size);
    }
}
