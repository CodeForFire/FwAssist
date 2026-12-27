using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.VisualTree;
using FwAssist.Helpers.Elektro;
using FwAssist.Helpers.Erstmassnahmen;
using FwAssist.Helpers.Motorsaege;
using FwAssist.Helpers.Schneelast;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// A drawing keeps its own colours in both themes, so ThemeContrastTests cannot see its labels. A
// label is small text, and has to reach 4.5:1 against what it is drawn on, as any other text
// (WCAG 1.4.3, Material's colour contrast). What it is drawn on is measured: the drawing is
// rendered without its labels, and each colour that covers a fair share of a label's box counts.
public class DrawingContrastTests
{
    private const double TextMinimum = 4.5;

    // A colour under less of the box than this is a line or an edge the label crosses, not its ground.
    private const double GroundShare = 0.2;

    [AvaloniaFact]
    public void Every_label_of_a_motorsaege_drawing_can_be_read_on_what_it_stands_on()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(MotorsaegeModule.HelperId);
        PhoneRender.Settle();
        var vm = Assert.IsType<MotorsaegeViewModel>(phone.Shell.Current);
        var problems = new List<string>();
        var drawings = 0;

        foreach (var seite in Enum.GetValues<MotorsaegeSeite>())
        {
            vm.Seite = seite;
            PhoneRender.Settle();
            foreach (var zeichnung in phone.Window.GetVisualDescendants().OfType<ZeichnungControl>().Where(z => z.IsEffectivelyVisible).ToList())
            {
                drawings++;
                problems.AddRange(Check(phone.Window, zeichnung, zeichnung.Key));
            }
        }

        Assert.Equal(17, drawings);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [AvaloniaFact]
    public void Every_label_of_an_elektro_drawing_can_be_read_on_what_it_stands_on()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(ElektroModule.HelperId);
        PhoneRender.Settle();
        var vm = Assert.IsType<ElektroViewModel>(phone.Shell.Current);
        var problems = new List<string>();
        var drawings = 0;

        foreach (var seite in Enum.GetValues<ElektroSeite>())
        {
            vm.Seite = seite;
            PhoneRender.Settle();
            foreach (var zeichnung in phone.Window.GetVisualDescendants().OfType<ZeichnungControl>().Where(z => z.IsEffectivelyVisible).ToList())
            {
                drawings++;
                problems.AddRange(Check(phone.Window, zeichnung, zeichnung.Key));
            }
        }

        Assert.Equal(6, drawings);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [AvaloniaFact]
    public void Every_label_of_the_erstmassnahmen_drawing_can_be_read_on_what_it_stands_on()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(ErstmassnahmenModule.HelperId);
        PhoneRender.Settle();
        Assert.IsType<ErstmassnahmenViewModel>(phone.Shell.Current).Seite = ErstmassnahmenSeite.Absperren;
        PhoneRender.Settle();

        var zeichnung = Assert.Single(phone.Window.GetVisualDescendants().OfType<ZeichnungControl>(), z => z.IsEffectivelyVisible);
        var labels = zeichnung.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.All(["ROT", "GELB", "GRÜN", "50 m", "100 m", "500 m", "1000 m"], l => Assert.Contains(l, labels));

        var problems = Check(phone.Window, zeichnung, zeichnung.Key);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [AvaloniaFact]
    public void Every_label_of_the_schneelast_drawing_can_be_read_on_what_it_stands_on()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(SchneelastModule.HelperId);
        PhoneRender.Settle();
        Assert.IsType<SchneelastViewModel>(phone.Shell.Current).Seite = SchneelastSeite.Einsatz;
        PhoneRender.Settle();

        var zeichnung = Assert.Single(phone.Window.GetVisualDescendants().OfType<ZeichnungControl>(), z => z.IsEffectivelyVisible);
        var problems = Check(phone.Window, zeichnung, zeichnung.Key);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static List<string> Check(Window window, Control zeichnung, string? key)
    {
        zeichnung.BringIntoView();
        PhoneRender.Settle();
        var labels = zeichnung.GetVisualDescendants().OfType<TextBlock>().Where(t => !string.IsNullOrWhiteSpace(t.Text)).ToList();
        foreach (var label in labels)
        {
            label.Opacity = 0;
        }

        PhoneRender.Settle();
        var ground = Pixels(window);
        foreach (var label in labels)
        {
            label.Opacity = 1;
        }

        PhoneRender.Settle();

        var problems = new List<string>();
        foreach (var label in labels)
        {
            var colour = Assert.IsAssignableFrom<ISolidColorBrush>(label.Foreground).Color;
            var box = Box(label, window);
            var grounds = Grounds(ground, box).ToList();
            if (grounds.Count == 0)
            {
                // A label outside the captured frame would otherwise pass unchecked.
                problems.Add($"{key}: \"{label.Text}\" has no visible background in the captured frame");
            }

            foreach (var under in grounds)
            {
                var ratio = Contrast(colour, under);
                if (ratio < TextMinimum)
                {
                    problems.Add($"{key}: \"{label.Text}\" {colour} on {under} is {ratio:0.00}:1");
                }
            }
        }

        return problems;
    }

    // The label's text, not its box: a centred label has a box wider than its words.
    private static PixelRect Box(TextBlock label, Window window)
    {
        var width = label.TextLayout.WidthIncludingTrailingWhitespace;
        var left = label.TextAlignment switch
        {
            TextAlignment.Center => (label.Bounds.Width - width) / 2,
            TextAlignment.Right => label.Bounds.Width - width,
            _ => 0,
        };
        var topLeft = label.TranslatePoint(new Point(left, 0), window) ?? default;
        var bottomRight = label.TranslatePoint(new Point(left + width, label.TextLayout.Height), window) ?? default;
        return new PixelRect(
            (int)Math.Round(topLeft.X),
            (int)Math.Round(topLeft.Y),
            Math.Max(1, (int)Math.Round(bottomRight.X - topLeft.X)),
            Math.Max(1, (int)Math.Round(bottomRight.Y - topLeft.Y)));
    }

    private static IEnumerable<Color> Grounds((int Width, int Height, uint[] Rgba) frame, PixelRect box)
    {
        var counts = new Dictionary<uint, int>();
        var total = 0;
        for (var y = Math.Max(0, box.Y); y < Math.Min(frame.Height, box.Bottom); y++)
        {
            for (var x = Math.Max(0, box.X); x < Math.Min(frame.Width, box.Right); x++)
            {
                var pixel = frame.Rgba[(y * frame.Width) + x];
                counts[pixel] = counts.GetValueOrDefault(pixel) + 1;
                total++;
            }
        }

        return counts.Where(c => c.Value >= total * GroundShare)
            .Select(c => Color.FromRgb((byte)c.Key, (byte)(c.Key >> 8), (byte)(c.Key >> 16)));
    }

    private static (int Width, int Height, uint[] Rgba) Pixels(Window window)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var buffer = frame.Lock();
        Assert.Equal(PixelFormat.Rgba8888, buffer.Format);
        var width = buffer.Size.Width;
        var height = buffer.Size.Height;
        var pixels = new uint[width * height];
        var row = new int[width];
        for (var y = 0; y < height; y++)
        {
            Marshal.Copy(buffer.Address + (y * buffer.RowBytes), row, 0, width);
            for (var x = 0; x < width; x++)
            {
                pixels[(y * width) + x] = (uint)row[x];
            }
        }

        return (width, height, pixels);
    }

    // WCAG 2.2 contrast ratio, as in ThemeContrastTests.
    private static double Contrast(Color one, Color other)
    {
        var (lighter, darker) = (Math.Max(Luminance(one), Luminance(other)), Math.Min(Luminance(one), Luminance(other)));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(Color colour) =>
        (0.2126 * Channel(colour.R)) + (0.7152 * Channel(colour.G)) + (0.0722 * Channel(colour.B));

    private static double Channel(byte value)
    {
        var share = value / 255.0;
        return share <= 0.03928 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
    }
}
