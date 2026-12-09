namespace TransparentWhileMoving.Tests;

public sealed class AppIconTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(32)]
    public void Load_ReturnsIconOfRequestedSize(int size)
    {
        using var icon = AppIcon.Load(new Size(size, size));
        Assert.Equal(size, icon.Width);
        Assert.Equal(size, icon.Height);
    }

    [Fact]
    public void Load_IconHasVisiblePixels()
    {
        using var icon = AppIcon.Load(new Size(32, 32));
        using var bmp = icon.ToBitmap();
        var opaque = 0;
        for (var y = 0; y < bmp.Height; y++)
            for (var x = 0; x < bmp.Width; x++)
                if (bmp.GetPixel(x, y).A > 0) opaque++;
        Assert.True(opaque > 32 * 32 / 2, $"visible pixels: {opaque}");
    }
}
