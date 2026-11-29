using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Kennzeichnungen;
using FwAssist.Ui.Theme;

namespace FwAssist.Acceptance.Tests;

// SCHRIFTGRÖSSE in Einstellungen scales the type of every page. `make phone-screenshots` writes the
// Kennzeichnungen at each size.
public partial class TextSizeRenderTests
{
    private const double BodySize = 14;
    private const double SubtitleSize = 16;
    private const double HeadingSize = 18;
    private const double ButtonSize = 13;

    private static T Named<T>(PhoneRender phone, string name)
        where T : Control =>
        phone.Window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    [AvaloniaTheory]
    [InlineData(TextSize.Klein, "klein")]
    [InlineData(TextSize.Mittel, "mittel")]
    [InlineData(TextSize.Gross, "gross")]
    public void A_helper_renders_its_text_at_the_chosen_size(TextSize size, string name)
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = size;
        phone.Shell.Open(KennzeichnungenModule.HelperId);
        PhoneRender.Settle();

        Named<TextBox>(phone, "Search").Text = "X423";
        PhoneRender.Settle();

        var scale = TextSizeSection.ScaleOf(size);
        Assert.Equal(HeadingSize * scale, Named<TextBlock>(phone, "GefahrnummerMeaning").FontSize, precision: 3);
        Assert.Equal(BodySize * scale, Named<TextBox>(phone, "Search").FontSize, precision: 3);

        // The group switch at the bottom keeps a glove-sized target and every label whole.
        var group = Named<RadioButton>(phone, "WarntafelGroup");
        Assert.True(group.Bounds.Height >= 48 - 0.5, $"The group switch is {group.Bounds.Height} high.");
        Assert.All(
            phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(r => r.IsEffectivelyVisible)
                .SelectMany(r => r.GetVisualDescendants().OfType<TextBlock>()),
            t => Assert.True(t.TextLayout.WidthIncludingTrailingWhitespace <= t.Bounds.Width + 0.5, $"{t.Text} is cut off."));

        phone.Capture($"schriftgroesse-{name}-kennzeichnungen.png");
    }

    [AvaloniaFact]
    public void Choosing_gross_in_einstellungen_scales_the_page_at_once_and_mittel_puts_it_back()
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = TextSize.Mittel;
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();
        var reset = Named<Button>(phone, "ResetOrder");
        Assert.Equal(ButtonSize, reset.FontSize, precision: 3);

        Named<RadioButton>(phone, "TextSizeGross").IsChecked = true;
        PhoneRender.Settle();

        Assert.Equal(TextSize.Gross, phone.Shell.TextSize.Selected);
        Assert.Equal(ButtonSize * 1.25, reset.FontSize, precision: 3);
        Assert.Equal(BodySize * 1.25, Named<RadioButton>(phone, "TextSizeGross").FontSize, precision: 3);
        phone.Capture("schriftgroesse-gross-einstellungen.png");

        Named<RadioButton>(phone, "TextSizeMittel").IsChecked = true;
        PhoneRender.Settle();

        Assert.Equal(ButtonSize, reset.FontSize, precision: 3);
    }

    // The overview's titles sit in a DataTemplate, where a size set on the element itself loses to
    // the .display style: they must follow SCHRIFTGRÖSSE all the same, and keep MITTEL's sizes.
    [AvaloniaTheory]
    [InlineData(TextSize.Mittel)]
    [InlineData(TextSize.Gross)]
    public void The_overview_titles_follow_the_text_size(TextSize size)
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = size;
        PhoneRender.Settle();

        var scale = TextSizeSection.ScaleOf(size);
        var texts = phone.Window.GetVisualDescendants().OfType<TextBlock>().ToList();
        Assert.All(texts.Where(t => t.Classes.Contains("group-title")), t => Assert.Equal(SubtitleSize * scale, t.FontSize, precision: 3));
        Assert.All(texts.Where(t => t.Classes.Contains("tile-title")), t => Assert.Equal(HeadingSize * scale, t.FontSize, precision: 3));
        Assert.Contains(texts, t => t.Classes.Contains("tile-title"));
    }

    [AvaloniaFact]
    public void Every_scaled_size_is_defined_so_none_of_them_silently_stays_put()
    {
        var app = Application.Current ?? throw new InvalidOperationException("No application.");

        Assert.All(TypeScale.Keys, key =>
            Assert.True(app.TryGetResource(key, null, out var value) && value is double, $"{key} is no size."));
    }

    // A literal FontSize does not follow SCHRIFTGRÖSSE. The drawings are the exception: their
    // labels sit at fixed places in a Canvas, which the Viewbox scales as a whole.
    [Fact]
    public void No_view_sets_a_font_size_by_number_outside_the_drawings()
    {
        var src = Path.Join(RepositoryRoot(), "src");
        var literal = LiteralFontSize();

        var offenders = Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Drawings{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => !f.EndsWith("Tokens.axaml", StringComparison.Ordinal))
            .Where(f => literal.IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(src, f))
            .ToList();

        Assert.Empty(offenders);
    }

    [GeneratedRegex("""FontSize(="|" Value=")[0-9]""")]
    private static partial Regex LiteralFontSize();

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Join(dir.FullName, "FwAssist.Host.slnf")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found above the test binaries.");
    }
}
