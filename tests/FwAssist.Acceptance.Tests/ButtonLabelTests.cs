using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Composition;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// At large text the Stoppuhr's ZURÜCKSETZEN broke into "ZURÜCKSETZ" and "EN" in half the width,
// though the word fits the page; the Sandsack's DEICHFUSSSICHERUNG lost its end (#252). A label of a
// button may break between words, and inside a word only where that word is wider than the button
// could ever be, the page less the button's own padding: then nothing but a smaller font could keep
// it whole. A web address may break anywhere.
public class ButtonLabelTests
{
    public static TheoryData<int, TextSize, double> Sizes => new()
    {
        { 412, TextSize.Gross, 2.0 },
        { 360, TextSize.Gross, 1.5 },
        { 320, TextSize.Gross, 2.0 },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Sizes))]
    public void No_button_label_loses_letters_or_breaks_inside_a_word_that_fits_the_page(int width, TextSize size, double scale)
    {
        var phone = new PhoneRender(mapUpdate: true);
        phone.Window.Width = width;
        phone.Shell.TextSize.Selected = size;
        phone.Shell.TextSize.SystemScale = scale;
        PhoneRender.Settle();
        var problems = new List<string>();

        problems.AddRange(Broken(phone).Select(p => "Übersicht: " + p));
        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            var tabs = phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab")).ToList();
            if (tabs.Count == 0)
            {
                problems.AddRange(Broken(phone).Select(p => $"{module.Title}: {p}"));
            }

            foreach (var tab in tabs)
            {
                tab.IsChecked = true;
                PhoneRender.Settle();
                problems.AddRange(Broken(phone).Select(p => $"{module.Title}, {tab.Content}: {p}"));
            }

            tabs.FirstOrDefault()?.IsChecked = true;
            phone.Shell.GoHome();
        }

        EinstellungenTabs.Visit(phone, page => problems.AddRange(Broken(phone).Select(p => $"{page}: {p}")));

        // Kept current, KARTEN lists what is on offer, and the overview says that there is an update.
        var maps = phone.Shell.Home.Maps;
        Assert.NotNull(maps);
        maps.KeepsCurrent = true;
        PhoneRender.SettleUntil(() => !maps.IsBusy);
        PhoneRender.Settle();
        problems.AddRange(Broken(phone).Select(p => "Kartenpakete auf Lager: " + p));
        phone.Shell.GoHome();
        PhoneRender.Settle();
        problems.AddRange(Broken(phone).Select(p => "Übersicht mit Hinweis: " + p));
        phone.Shell.Home.OpenAboutCommand.Execute(null);
        PhoneRender.Settle();
        problems.AddRange(Broken(phone).Select(p => "Info: " + p));

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct()));
    }

    private static IEnumerable<string> Broken(PhoneRender phone)
    {
        // The widest a line of a page can be: the page's column less its margins.
        var page = Math.Min(phone.Window.Bounds.Width, 640) - 32;
        foreach (var (button, text) in phone.Window.GetVisualDescendants().OfType<Button>()
                     .Where(b => b.IsEffectivelyVisible)
                     .SelectMany(b => b.GetVisualDescendants().OfType<TextBlock>().Select(t => (Button: b, Text: t)))
                     .Where(p => p.Text.IsEffectivelyVisible && !string.IsNullOrEmpty(p.Text.Text)))
        {
            var label = text.Text ?? string.Empty;
            if (label.Contains("://", StringComparison.Ordinal))
            {
                continue;
            }

            // A space at the end of a wrapped line may hang past the edge, and layout rounding may
            // give a pixel less than the text measures: neither cuts a letter.
            if (text.TextLayout.Width > text.Bounds.Width + 1)
            {
                yield return string.Create(CultureInfo.InvariantCulture, $"\"{label}\" needs {text.TextLayout.Width:0} but has {text.Bounds.Width:0}");
                continue;
            }

            foreach (var at in text.TextLayout.TextLines.Skip(1).Select(l => l.FirstTextSourceIndex))
            {
                if (at <= 0 || at >= label.Length || label[at - 1] is ' ' or '-' || label[at] == ' ')
                {
                    continue;
                }

                var word = WordAround(label, at);
                var widest = page - button.Padding.Left - button.Padding.Right - button.BorderThickness.Left - button.BorderThickness.Right;
                if (Width(text, word) <= widest)
                {
                    yield return $"\"{label}\" breaks inside \"{word}\"";
                }
            }
        }
    }

    // The word the break at index falls in, by the breaks TabGrid allows.
    private static string WordAround(string label, int index)
    {
        var start = 0;
        foreach (var word in TabGrid.Words(label))
        {
            var begin = label.IndexOf(word, start, StringComparison.Ordinal);
            if (index > begin && index < begin + word.Length)
            {
                return word;
            }

            start = begin + word.Length;
        }

        return label;
    }

    private static double Width(TextBlock text, string word)
    {
        using var layout = new TextLayout(word, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, null);
        return layout.WidthIncludingTrailingWhitespace;
    }
}
