using System.Windows.Media;
using xDocHunter.Themes;
using Xunit;

namespace xDocHunter.Tests;

public class StylePalettesTests
{
    [Fact]
    public void AllStyles_ContainThreeEntries()
    {
        Assert.Equal(3, StylePalettes.AllStyles.Count);
        Assert.Contains(StylePalettes.AllStyles, s => s.Style == UiStyle.Swiss);
        Assert.Contains(StylePalettes.AllStyles, s => s.Style == UiStyle.Cobalt);
        Assert.Contains(StylePalettes.AllStyles, s => s.Style == UiStyle.WarmStudio);
    }

    [Theory]
    [InlineData(UiStyle.Swiss, false)]
    [InlineData(UiStyle.Swiss, true)]
    [InlineData(UiStyle.Cobalt, false)]
    [InlineData(UiStyle.Cobalt, true)]
    [InlineData(UiStyle.WarmStudio, false)]
    [InlineData(UiStyle.WarmStudio, true)]
    public void CreateOverlay_DefinesRequiredBrushesFrozen(UiStyle style, bool isDark)
    {
        var dict = StylePalettes.CreateOverlay(style, isDark);
        string[] keys =
        [
            "BackgroundBrush", "SurfaceBrush", "CardBrush", "ForegroundBrush",
            "PrimaryBrush", "PrimaryForegroundBrush", "PrimarySoftBrush",
            "WarmAccentBrush", "RailBackgroundBrush", "BadgeFolderBg"
        ];

        foreach (var k in keys)
        {
            Assert.True(dict.Contains(k), $"Missing brush key {k} for {style} (dark={isDark})");
            var brush = Assert.IsType<SolidColorBrush>(dict[k]);
            Assert.True(brush.IsFrozen, $"Brush {k} should be frozen");
        }
    }
}
