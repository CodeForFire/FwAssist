using System.Globalization;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using FwAssist.Ui.Map;

namespace FwAssist.Acceptance.Tests;

/// <summary>The flags' texts are laid out once, not again at every step of a pinch (#307).</summary>
public sealed class MarkerTextCacheTests
{
    private static readonly Typeface Regular = new(FontFamily.Default);

    [AvaloniaFact]
    public void A_text_shown_again_is_not_laid_out_again()
    {
        var texts = new MarkerTextCache();

        var first = texts.Get("DN 100", 13, WaterPointMarkers.Ink, Regular);
        texts.Trim();

        Assert.Same(first, texts.Get("DN 100", 13, WaterPointMarkers.Ink, Regular));
        texts.Clear();
    }

    [AvaloniaFact]
    public void The_same_text_in_another_size_ink_or_weight_is_a_text_of_its_own()
    {
        var texts = new MarkerTextCache();

        var plain = texts.Get("100", 13, WaterPointMarkers.Ink, Regular);

        Assert.NotSame(plain, texts.Get("100", 14, WaterPointMarkers.Ink, Regular));
        Assert.NotSame(plain, texts.Get("100", 13, WaterPointMarkers.SignBrush, Regular));
        Assert.NotSame(plain, texts.Get("100", 13, WaterPointMarkers.Ink, new Typeface(FontFamily.Default, weight: FontWeight.Bold)));
        texts.Clear();
    }

    [AvaloniaFact]
    public void Texts_do_not_pile_up_past_the_capacity()
    {
        var texts = new MarkerTextCache();
        for (var i = 0; i < MarkerTextCache.Capacity; i++)
        {
            texts.Get(i.ToString(CultureInfo.InvariantCulture), 13, WaterPointMarkers.Ink, Regular);
        }

        texts.Trim();
        Assert.Equal(MarkerTextCache.Capacity, texts.Count);

        texts.Get("one more", 13, WaterPointMarkers.Ink, Regular);
        texts.Trim();
        Assert.Equal(0, texts.Count);
    }
}
