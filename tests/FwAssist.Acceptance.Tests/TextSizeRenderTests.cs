using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Hydranten;
using FwAssist.Helpers.Kennzeichnungen;
using FwAssist.Helpers.Sandsack;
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

    // What a step of the type ramp is on this page right now: SCHRIFTGRÖSSE times Android's font
    // size, which RENDER_FONTSCALE sets for a whole run, and never below the smallest size.
    private static double At(PhoneRender phone, double size) => TypeScale.Scaled(size, phone.Shell.TextSize.Scale);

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

        Assert.Equal(At(phone, HeadingSize), Named<TextBlock>(phone, "GefahrnummerMeaning").FontSize, precision: 3);
        Assert.Equal(At(phone, BodySize), Named<TextBox>(phone, "Search").FontSize, precision: 3);

        // The group tabs at the top keep a glove-sized target and every label whole.
        var group = Named<RadioButton>(phone, "WarntafelGroup");
        Assert.True(group.Bounds.Height >= 48 - 0.5, $"The group tab is {group.Bounds.Height} high.");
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
        var mittel = At(phone, ButtonSize);
        Assert.Equal(mittel, reset.FontSize, precision: 3);

        Named<RadioButton>(phone, "TextSizeGross").IsChecked = true;
        PhoneRender.Settle();

        Assert.Equal(TextSize.Gross, phone.Shell.TextSize.Selected);
        Assert.Equal(At(phone, ButtonSize), reset.FontSize, precision: 3);
        Assert.Equal(At(phone, BodySize), Named<RadioButton>(phone, "TextSizeGross").FontSize, precision: 3);
        phone.Capture("schriftgroesse-gross-einstellungen.png");

        Named<RadioButton>(phone, "TextSizeMittel").IsChecked = true;
        PhoneRender.Settle();

        Assert.Equal(mittel, reset.FontSize, precision: 3);
    }

    // Android's own font size (Einstellungen > Anzeige) multiplies SCHRIFTGRÖSSE: MainActivity hands
    // it to the shell, and the page follows as it does for the app's own choice.
    [AvaloniaFact]
    public void The_systems_font_size_scales_the_page_on_top_of_the_chosen_size()
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = TextSize.Mittel;

        // The test sets Android's font size itself, so it starts from none, whatever RENDER_FONTSCALE says.
        phone.Shell.TextSize.SystemScale = 1.0;
        phone.Shell.Open(KennzeichnungenModule.HelperId);
        PhoneRender.Settle();
        var search = Named<TextBox>(phone, "Search");
        Assert.Equal(BodySize, search.FontSize, precision: 3);

        phone.Shell.TextSize.SystemScale = 1.3;
        PhoneRender.Settle();

        Assert.Equal(BodySize * 1.3, search.FontSize, precision: 3);

        phone.Shell.TextSize.Selected = TextSize.Gross;
        PhoneRender.Settle();

        Assert.Equal(BodySize * 1.3 * 1.25, search.FontSize, precision: 3);
        phone.Capture("schriftgroesse-system-130-gross-kennzeichnungen.png");
    }

    // A row of the Hydrantenkarte's list has two lines. A fixed 48 dp cut the second one off from
    // about 135 %; the row grows instead, and never falls below the glove-sized 48 dp.
    [AvaloniaTheory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void A_two_line_button_grows_with_its_text(double systemScale)
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = TextSize.Mittel;
        phone.Shell.TextSize.SystemScale = systemScale;
        phone.Shell.Open(HydrantenModule.HelperId);
        var vm = Assert.IsType<HydrantenkarteViewModel>(phone.Shell.Current);
        PhoneRender.SettleUntil(() => vm.Hydranten.Count > 0);
        vm.TapCommand.Execute(FictionalRegionPack.Musterstrasse1);
        PhoneRender.Settle();
        vm.NaechsteHydrantenCommand.Execute(null);
        PhoneRender.Settle();

        var rows = Named<ItemsControl>(phone, "NearestRows").GetVisualDescendants().OfType<Button>().ToList();
        Assert.Equal(3, rows.Count);
        Assert.All(rows, row =>
        {
            // What the text needs, not what it was given: a fixed height hands the lines less.
            // The number stands beside the two lines, not over them, so only they are added up.
            var lines = row.GetVisualDescendants().OfType<TextBlock>()
                .Where(t => !t.GetVisualAncestors().OfType<Border>().Any(b => b.Classes.Contains("nummer")))
                .Sum(t => t.TextLayout.Height);
            Assert.True(row.Bounds.Height >= 48 - 0.5, $"The row is {row.Bounds.Height} high.");
            Assert.True(
                lines <= row.Bounds.Height + 0.5,
                $"The row is {row.Bounds.Height} high, its two lines need {lines}.");
        });

        // The section label above them takes a second line rather than losing its end.
        var label = Named<StackPanel>(phone, "NearestList").GetVisualDescendants().OfType<TextBlock>()
            .First(t => t.Classes.Contains("overline"));
        Assert.True(
            label.TextLayout.WidthIncludingTrailingWhitespace <= label.Bounds.Width + 0.5,
            $"{label.Text} is cut off.");
        phone.Capture($"schriftgroesse-system-{systemScale * 100:0}-hydrantenkarte.png");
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

        var texts = phone.Window.GetVisualDescendants().OfType<TextBlock>().ToList();
        Assert.All(texts.Where(t => t.Classes.Contains("group-title")), t => Assert.Equal(At(phone, SubtitleSize), t.FontSize, precision: 3));
        Assert.All(texts.Where(t => t.Classes.Contains("tile-title")), t => Assert.Equal(At(phone, HeadingSize), t.FontSize, precision: 3));
        Assert.Contains(texts, t => t.Classes.Contains("tile-title"));
    }

    // Labels, section titles and field errors were 11 px, and 9.6 px at KLEIN (#129).
    [AvaloniaFact]
    public void No_step_of_the_type_ramp_is_below_eleven_and_labels_are_at_least_twelve()
    {
        var app = Application.Current ?? throw new InvalidOperationException("No application.");
        double Step(string key) => app.TryGetResource(key, null, out var value) && value is double size ? size : 0;

        Assert.All(TypeScale.Keys, key => Assert.True(Step(key) >= TypeScale.Smallest, $"{key} is {Step(key)}."));
        Assert.True(Step("FontSizeSmall") >= 12, $"FontSizeSmall is {Step("FontSizeSmall")}.");
    }

    [Theory]
    [InlineData(12, 1.0, 12)]
    [InlineData(12, 2.0, 24)]
    [InlineData(12, 0.875, 11)]
    [InlineData(11, 0.875, 11)]
    [InlineData(14, 0.875, 12.25)]
    [InlineData(14, 0.5, 11)]
    [InlineData(10, 0.875, 10)]
    [InlineData(10, 1.5, 15)]
    public void A_step_scales_but_not_below_the_smallest_readable_size(double size, double scale, double expected) =>
        Assert.Equal(expected, TypeScale.Scaled(size, scale), precision: 3);

    [AvaloniaFact]
    public void At_klein_a_label_and_an_error_stay_readable_and_the_error_is_the_larger()
    {
        var phone = new PhoneRender();
        phone.Shell.TextSize.Selected = TextSize.Klein;

        // Not whatever RENDER_FONTSCALE says: far enough below KLEIN the floor makes both sizes 11.
        phone.Shell.TextSize.SystemScale = 1.0;
        phone.Shell.Open(SandsackModule.HelperId);
        var page = Assert.IsType<SandsackViewModel>(phone.Shell.Current);
        page.Laenge.Text = "abc";
        PhoneRender.Settle();

        var texts = phone.Window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).ToList();
        var label = texts.First(t => t.Classes.Contains("overline"));
        var error = texts.Single(t => t.Classes.Contains("field-error"));
        Assert.True(label.FontSize >= TypeScale.Smallest, $"The label is {label.FontSize}.");
        Assert.True(error.FontSize > label.FontSize, $"The error is {error.FontSize}, the label {label.FontSize}.");
        phone.Capture("sandsack-klein-fehler.png");

        phone.Shell.TextSize.Selected = TextSize.Mittel;
        PhoneRender.Settle();
        phone.Capture("sandsack-mittel-fehler.png");
    }

    [AvaloniaFact]
    public void Every_scaled_size_is_defined_so_none_of_them_silently_stays_put()
    {
        var app = Application.Current ?? throw new InvalidOperationException("No application.");

        Assert.All(TypeScale.Keys, key =>
            Assert.True(app.TryGetResource(key, null, out var value) && value is double, $"{key} is no size."));
    }

    // A literal FontSize does not follow SCHRIFTGRÖSSE. The drawings are the exception: their
    // labels sit at fixed places in a Canvas, which the Viewbox scales as a whole. A drawing
    // follows SCHRIFTGRÖSSE by growing as a whole (DrawingZoomTests).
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
