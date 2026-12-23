using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Referenz;
using FwAssist.Composition;
using FwAssist.Helpers.DekonPlatz;
using FwAssist.Helpers.Elektro;
using FwAssist.Helpers.Erstmassnahmen;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Hydranten;
using FwAssist.Helpers.Kennzeichnungen;
using FwAssist.Helpers.Motorsaege;
using FwAssist.Helpers.RthLandeplatz;
using FwAssist.Helpers.Seilwinde;
using FwAssist.Helpers.Stoppuhr;
using FwAssist.Helpers.Strahlenschutz;
using FwAssist.Helpers.Tuis;
using FwAssist.Helpers.Zmz;

namespace FwAssist.Acceptance.Tests;

// The title bar's button and its list (#280). A list is only worth opening when "AUF DIESER SEITE"
// is true, so every abbreviation is looked for on every tab.
public class AbkuerzungenTests
{
    // The Hydrantenkarte shows DN and FZG only with a hydrant and a vehicle on the map.
    public static TheoryData<string> HelpersWithAbbreviations =>
    [
        SeilwindeModule.HelperId,
        MotorsaegeModule.HelperId,
        ElektroModule.HelperId,
        ErstmassnahmenModule.HelperId,
        KennzeichnungenModule.HelperId,
        RthLandeplatzModule.HelperId,
        TuisModule.HelperId,
        StrahlenschutzModule.HelperId,
        DekonPlatzModule.HelperId,
        StoppuhrModule.HelperId,
        FunkalphabetModule.HelperId,
        ZmzModule.HelperId,
    ];

    private static PhoneRender Open(string helperId)
    {
        var phone = new PhoneRender();
        phone.Shell.Open(helperId);
        PhoneRender.Settle();
        return phone;
    }

    private static ObservableObject PageOf(PhoneRender phone) => phone.Shell.Current;

    private static T Named<T>(PhoneRender phone, string name)
        where T : Control =>
        phone.Window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    // The title and the page, without QUELLEN: that list is the same on every tab and gives its
    // publishers with their titles.
    private static IEnumerable<string> VisibleTexts(PhoneRender phone) =>
        phone.Window.GetVisualDescendants().OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible && !t.GetVisualAncestors().OfType<Control>().Any(a => a.Name == "SourceList"))
            .Select(t => t.Text ?? string.Empty);

    // What a tab shows, with every Zeitvorgabe of the Stoppuhr and every card of the ZMZ opened.
    private static string TextOfTab(PhoneRender phone)
    {
        var texts = VisibleTexts(phone).ToList();
        if (PageOf(phone) is ZmzViewModel { IsLagen: true } zmz)
        {
            foreach (var lage in Zmzinhalte.Lagen)
            {
                zmz.ChooseLageCommand.Execute(lage);
                PhoneRender.Settle();
                texts.AddRange(VisibleTexts(phone));
            }
        }

        if (PageOf(phone) is StoppuhrViewModel stoppuhr)
        {
            foreach (var vorgabe in stoppuhr.Vorgaben)
            {
                vorgabe.IsSelected = true;
                PhoneRender.Settle();
                texts.AddRange(VisibleTexts(phone));
            }
        }

        return string.Join('\n', texts);
    }

    private static bool Shows(string text, string kurz) =>
        Regex.IsMatch(text, $@"(?<![\p{{L}}\d]){Regex.Escape(kurz)}(?![\p{{L}}\d])", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    [AvaloniaTheory]
    [MemberData(nameof(HelpersWithAbbreviations))]
    public void An_abbreviation_is_listed_for_exactly_the_tabs_it_is_on(string helperId)
    {
        var phone = Open(helperId);
        var helper = Assert.IsAssignableFrom<IMitAbkuerzungen>(phone.Shell.Current);
        var tabs = phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(b => b.Classes.Contains("tab")).ToList();
        var shown = new Dictionary<string, string>(StringComparer.Ordinal);
        if (helper.AktuelleSeite is null)
        {
            var texts = new List<string> { TextOfTab(phone) };
            foreach (var tab in tabs)
            {
                tab.IsChecked = true;
                PhoneRender.Settle();
                texts.Add(TextOfTab(phone));
            }

            shown.Add(string.Empty, string.Join('\n', texts));
        }
        else
        {
            foreach (var tab in tabs)
            {
                tab.IsChecked = true;
                PhoneRender.Settle();
                shown.Add(helper.AktuelleSeite, TextOfTab(phone));
            }
        }

        var problems = helper.Abkuerzungen
            .Select(a => (
                a.Kurz,
                Listed: string.Join(", ", shown.Keys.Where(a.IsAuf)),
                Seen: string.Join(", ", shown.Where(s => Shows(s.Value, a.Kurz)).Select(s => s.Key)),
                Nowhere: !shown.Values.Any(text => Shows(text, a.Kurz))))
            .Where(a => a.Nowhere || a.Listed != a.Seen)
            .Select(a => $"{a.Kurz}: listed for [{a.Listed}], on screen on [{a.Seen}]{(a.Nowhere ? ", nowhere" : string.Empty)}")
            .ToList();

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    [AvaloniaFact]
    public void Every_list_is_alphabetical_and_explains_each_abbreviation_once()
    {
        foreach (var module in CompositionRoot.Modules)
        {
            if (PageOf(Open(module.Id)) is not IMitAbkuerzungen helper)
            {
                continue;
            }

            var keys = helper.Abkuerzungen.Select(a => a.Kurz).ToList();
            Assert.Equal(keys.Order(StringComparer.InvariantCultureIgnoreCase), keys);
            Assert.Equal(keys.Distinct(StringComparer.Ordinal), keys);
            Assert.All(helper.Abkuerzungen, a => Assert.False(string.IsNullOrWhiteSpace(a.Bedeutung), $"{module.Title}: {a.Kurz}"));
        }
    }

    [AvaloniaFact]
    public void The_button_is_glove_sized_named_and_only_on_a_helper_with_abbreviations()
    {
        var phone = new PhoneRender();
        Assert.False(Named<Button>(phone, "AbkuerzungenButton").IsEffectivelyVisible);

        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            var button = Named<Button>(phone, "AbkuerzungenButton");
            Assert.Equal(module.Id == HydrantenModule.HelperId || HelpersWithAbbreviations.Any(h => h.Data == module.Id), button.IsEffectivelyVisible);
            Assert.Equal(phone.Shell.Current is IMitAbkuerzungen, button.IsEffectivelyVisible);
            if (button.IsEffectivelyVisible)
            {
                Assert.True(button.Bounds is { Width: >= 48, Height: >= 48 }, module.Title);
                Assert.Equal("Abkürzungen", AutomationProperties.GetName(button));
            }
        }
    }

    [AvaloniaFact]
    public void The_list_covers_the_page_and_schliessen_returns_to_the_same_place()
    {
        var phone = Open(ElektroModule.HelperId);
        Named<RadioButton>(phone, "AbstandTab").IsChecked = true;
        PhoneRender.Settle();
        phone.Capture("elektro-abstand.png");
        var scroller = Named<ScrollViewer>(phone, "Scroller");
        scroller.Offset = new(0, 200);
        PhoneRender.Settle();

        phone.Shell.ToggleAbkuerzungenCommand.Execute(null);
        PhoneRender.Settle();
        phone.Capture("elektro-abkuerzungen.png");

        Assert.False(scroller.IsEffectivelyVisible);
        var texts = VisibleTexts(phone).ToList();
        Assert.Contains("NS", texts);
        Assert.True(texts.IndexOf("NS") < texts.IndexOf(Abkuerzungsverzeichnis.AndereSeiten));
        Assert.True(texts.IndexOf("CM") > texts.IndexOf(Abkuerzungsverzeichnis.AndereSeiten));

        var close = Named<Button>(phone, "AbkuerzungenSchliessen");
        Assert.True(close.Bounds.Height >= 48);
        close.Command?.Execute(null);
        PhoneRender.Settle();

        Assert.True(scroller.IsEffectivelyVisible);
        Assert.Equal(200, scroller.Offset.Y, precision: 0);
        Assert.True(Named<RadioButton>(phone, "AbstandTab").IsChecked);
    }

    [AvaloniaFact]
    public void At_the_largest_text_on_a_320_dp_phone_no_abbreviation_or_meaning_is_cut_off()
    {
        var phone = new PhoneRender();
        phone.Window.Width = 320;
        phone.Shell.TextSize.SystemScale = 2.0;
        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            phone.Shell.ToggleAbkuerzungenCommand.Execute(null);
            PhoneRender.Settle();
            var list = Named<Grid>(phone, "Abkuerzungen");
            foreach (var text in list.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible))
            {
                var right = (text.TranslatePoint(default, phone.Window)?.X ?? 0) + text.TextLayout.WidthIncludingTrailingWhitespace;
                Assert.True(right <= 320.5, $"{module.Title}: {text.Text} ends at {right}.");
            }
        }
    }
}
