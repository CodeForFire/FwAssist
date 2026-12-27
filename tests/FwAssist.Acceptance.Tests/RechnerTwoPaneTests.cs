using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.Baustoffe;
using FwAssist.Helpers.Sandsack;
using FwAssist.Helpers.Schaummittel;
using FwAssist.Helpers.Schneelast;
using FwAssist.Helpers.Seilwinde;
using FwAssist.Helpers.Strahlenschutz;
using FwAssist.Helpers.Wasserfoerderung;
using FwAssist.Ui.Views;

namespace FwAssist.Acceptance.Tests;

// On a tablet held sideways a Rechner's results stand beside its inputs, so they are in view while the
// soft keyboard takes the lower half. The Galaxy Tab Active Pro is 1280 x 800 dp, its keyboard 288 high.
public class RechnerTwoPaneTests
{
    private const double Keyboard = 288;

    // Every Rechner, with the control that has to be in view while typing.
    private static readonly Dictionary<string, string> Rechner = new()
    {
        [SchaummittelModule.HelperId] = "Results",
        [SandsackModule.HelperId] = "Results",
        [StrahlenschutzModule.HelperId] = "Results",
        [BaustoffeModule.HelperId] = "Results",
        [SeilwindeModule.HelperId] = "Zugkraft",
        [SchneelastModule.HelperId] = "Results",
        [WasserfoerderungModule.HelperId] = "Abstand",
    };

    public static TheoryData<string, int, int> Wide => Each((840, 800), (1280, 800), (915, 412));

    public static TheoryData<string, int, int> Narrow => Each((412, 915), (800, 1280));

    // The Wasserförderung has no ZURÜCKSETZEN: its button is the next step.
    public static TheoryData<string, int, int> WithReset =>
        Each(Rechner.Keys.Where(id => id != WasserfoerderungModule.HelperId), (412, 915), (1280, 800));

    public static TheoryData<string> All => [.. Rechner.Keys];

    public static TheoryData<string, double> LargeText
    {
        get
        {
            var data = new TheoryData<string, double>();
            foreach (var id in Rechner.Keys)
            {
                data.Add(id, 1.3);
                data.Add(id, 2.0);
            }

            return data;
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Wide))]
    public void On_a_wide_window_the_results_stand_beside_the_inputs(string helperId, int width, int height)
    {
        var phone = Open(helperId, width, height);
        phone.Capture($"{helperId}-{width}.png");

        var inputs = Place(phone, "Eingaben");
        var results = Place(phone, "Ergebnisse");

        Assert.True(results.X >= inputs.Right, $"The results start at {results.X}, the inputs end at {inputs.Right}.");
        Assert.Equal(inputs.Y, results.Y, precision: 0);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Narrow))]
    public void On_a_narrower_window_the_results_follow_the_inputs(string helperId, int width, int height)
    {
        var phone = Open(helperId, width, height);
        phone.Capture($"{helperId}-{width}.png");

        var inputs = Place(phone, "Eingaben");
        var results = Place(phone, "Ergebnisse");

        Assert.Equal(inputs.X, results.X, precision: 0);
        Assert.Equal(inputs.Bottom + 12, results.Y, precision: 0);
    }

    [AvaloniaTheory]
    [MemberData(nameof(WithReset))]
    public void The_buttons_give_way_to_the_form_while_the_keyboard_is_open(string helperId, int width, int height)
    {
        var phone = Open(helperId, width, height);
        Assert.True(Named(phone, "ResetButton").IsEffectivelyVisible);

        Type(phone);
        phone.Capture($"{helperId}-{width}-typing.png");
        Assert.False(Named(phone, "ResetButton").IsEffectivelyVisible);

        CloseKeyboard(phone);
        Assert.True(Named(phone, "ResetButton").IsEffectivelyVisible);
    }

    [AvaloniaTheory]
    [MemberData(nameof(WithReset))]
    public void Rueckgaengig_gives_way_too_although_there_is_something_to_undo(string helperId, int width, int height)
    {
        var phone = Open(helperId, width, height);
        var reset = (Button)Named(phone, "ResetButton");
        Assert.NotNull(reset.Command);
        reset.Command.Execute(null);
        PhoneRender.Settle();
        Assert.True(Named(phone, "UndoButton").IsEffectivelyVisible);

        Type(phone);
        Assert.False(Named(phone, "UndoButton").IsEffectivelyVisible);

        CloseKeyboard(phone);
        Assert.True(Named(phone, "UndoButton").IsEffectivelyVisible);
    }

    [AvaloniaTheory]
    [MemberData(nameof(All))]
    public void The_result_is_in_view_while_typing_on_a_tablet_held_sideways(string helperId)
    {
        var phone = Open(helperId, 1280, 800);
        Type(phone);

        var result = Place(phone, Rechner[helperId]);

        Assert.True(result.Height > 0, "There is no result.");
        Assert.True(result.Bottom <= phone.Window.Bounds.Height - Keyboard, $"The result ends at {result.Bottom}.");
    }

    // The last field and the last line of the working have to be reachable in panes that scroll alone.
    [AvaloniaTheory]
    [MemberData(nameof(LargeText))]
    public void At_large_text_each_pane_scrolls_to_its_end(string helperId, double scale)
    {
        var phone = Open(helperId, 1280, 800, scale);
        Type(phone);
        phone.Capture($"{helperId}-1280-large-{scale * 100:0}.png");

        foreach (var name in new[] { "Eingaben", "Ergebnisse" })
        {
            var pane = (ScrollViewer)Named(phone, name);
            Assert.True(pane.Extent.Width <= pane.Viewport.Width + 0.5, $"{name} is cut off on the right.");
            Assert.True(Place(phone, name).Bottom <= phone.Window.Bounds.Height - Keyboard + 0.5, $"{name} reaches under the keyboard.");
            pane.ScrollToEnd();
            PhoneRender.Settle();
            Assert.Equal(pane.Extent.Height - pane.Viewport.Height, pane.Offset.Y, precision: 0);
        }
    }

    // Reference text beside no inputs would run 1000 dp wide, too long a line to read.
    [AvaloniaTheory]
    [InlineData(SandsackModule.HelperId, "DeichverteidigungTab", "Deich")]
    [InlineData(StrahlenschutzModule.HelperId, "EinsatzMode", "Ergebnisse")]
    [InlineData(StrahlenschutzModule.HelperId, "StrahlungMode", "Ergebnisse")]
    [InlineData(BaustoffeModule.HelperId, "StahlTab", "Ergebnisse")]
    [InlineData(SeilwindeModule.HelperId, "UmlenkungenTab", "Umlenkungen")]
    [InlineData(SchneelastModule.HelperId, "EinsatzTab", "Ergebnisse")]
    public void A_reference_tab_stays_a_column_in_the_middle(string helperId, string tab, string content)
    {
        var phone = Open(helperId, 1280, 800);
        ((RadioButton)Named(phone, tab)).IsChecked = true;
        PhoneRender.Settle();
        phone.Capture($"{helperId}-1280-{tab}.png");

        var column = Place(phone, content);

        Assert.Equal(640, column.Width, precision: 0);
        Assert.Equal((1280 - 640) / 2, column.X, precision: 0);
        var pane = (ScrollViewer)Named(phone, content);
        pane.ScrollToEnd();
        PhoneRender.Settle();
        Assert.Equal(pane.Extent.Height - pane.Viewport.Height, pane.Offset.Y, precision: 0);
    }

    [AvaloniaFact]
    public void Another_baustoffe_tab_starts_at_its_first_line_with_two_panes()
    {
        var phone = Open(BaustoffeModule.HelperId, 1280, 800);
        var pane = (ScrollViewer)Named(phone, "Ergebnisse");
        pane.ScrollToEnd();
        PhoneRender.Settle();
        Assert.True(pane.Offset.Y > 0);

        ((RadioButton)Named(phone, "StahlTab")).IsChecked = true;
        PhoneRender.Settle();

        Assert.Equal(0, pane.Offset.Y, precision: 0);
    }

    [AvaloniaFact]
    public void Another_schneelast_tab_starts_at_its_first_line_with_two_panes()
    {
        var phone = Open(SchneelastModule.HelperId, 1280, 800);
        Type(phone);
        var panes = new[] { (ScrollViewer)Named(phone, "Eingaben"), (ScrollViewer)Named(phone, "Ergebnisse") };
        foreach (var pane in panes)
        {
            pane.ScrollToEnd();
        }

        PhoneRender.Settle();
        Assert.All(panes, p => Assert.True(p.Offset.Y > 0, $"{p.Name} does not scroll."));

        ((RadioButton)Named(phone, "ZoneTab")).IsChecked = true;
        PhoneRender.Settle();

        Assert.All(panes, p => Assert.Equal(0, p.Offset.Y, precision: 0));
    }

    [AvaloniaFact]
    public void The_schneelast_of_the_norm_is_in_view_beside_the_zone_while_typing()
    {
        var phone = Open(SchneelastModule.HelperId, 1280, 800);
        var page = Assert.IsType<SchneelastViewModel>(phone.Shell.Current);
        ((RadioButton)Named(phone, "ZoneTab")).IsChecked = true;
        page.Zonen[^1].IsChosen = true;
        page.Hoehe.Text = "450";
        PhoneRender.Settle();
        Type(phone);
        phone.Capture("schneelast-1280-zone-typing.png");

        var inputs = Place(phone, "Eingaben");
        var result = Place(phone, "NormResults");

        Assert.True(result.Height > 0, "There is no result.");
        Assert.True(result.X >= inputs.Right, $"The result starts at {result.X}, the inputs end at {inputs.Right}.");
        Assert.True(result.Bottom <= phone.Window.Bounds.Height - Keyboard, $"The result ends at {result.Bottom}.");
    }

    // Both tabs of the Wasserförderung start with the same settings, each on a page of its own.
    [AvaloniaFact]
    public void The_wasserfoerderung_shows_the_spacing_beside_the_settings_on_abfahren_too()
    {
        var phone = Open(WasserfoerderungModule.HelperId, 1280, 800);
        ((RadioButton)Named(phone, "AbfahrenTab")).IsChecked = true;
        PhoneRender.Settle();
        phone.Capture("wasserfoerderung-1280-abfahren.png");

        var inputs = Place(phone, "Eingaben");
        var results = Place(phone, "Ergebnisse");
        var page = Place(phone, "Einstellungsseite");

        Assert.True(results.X >= inputs.Right, $"The results start at {results.X}, the inputs end at {inputs.Right}.");
        Assert.Equal(inputs.Y, results.Y, precision: 0);
        Assert.Equal(1040, page.Width, precision: 0);
        Assert.Equal((1280 - 1040) / 2, page.X, precision: 0);
    }

    // A third of a pane is seldom a whole pixel, so the last choice of a row may end one beyond the
    // list, which would cut off its edge.
    [AvaloniaTheory]
    [InlineData(412, 915)]
    [InlineData(915, 412)]
    [InlineData(1280, 800)]
    public void No_choice_of_the_wasserfoerderung_loses_its_edge(int width, int height)
    {
        var phone = Open(WasserfoerderungModule.HelperId, width, height);
        var pane = Named(phone, "Eingaben");
        var choices = pane.GetVisualDescendants().OfType<RadioButton>().ToList();
        Assert.NotEmpty(choices);

        foreach (var choice in choices)
        {
            foreach (var around in choice.GetVisualAncestors().TakeWhile(v => v != pane).Where(v => v.ClipToBounds && v is not ScrollContentPresenter))
            {
                var at = choice.TranslatePoint(default, around)
                    ?? throw new InvalidOperationException("The choice is not in the pane.");
                Assert.True(at.X + choice.Bounds.Width <= around.Bounds.Width, $"{around} cuts off a choice at {around.Bounds.Width}, it ends at {at.X + choice.Bounds.Width}.");
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(412, 915)]
    [InlineData(1280, 800)]
    public void The_next_step_of_the_wasserfoerderung_stays_in_reach_while_typing(int width, int height)
    {
        var phone = Open(WasserfoerderungModule.HelperId, width, height);
        Type(phone);
        phone.Capture($"wasserfoerderung-{width}-typing.png");

        var next = Place(phone, "Weiter");

        Assert.True(Named(phone, "Weiter").IsEffectivelyVisible);
        Assert.True(next.Bottom <= phone.Window.Bounds.Height - Keyboard, $"WEITER ends at {next.Bottom}.");
    }

    // The bar keeps the Zugkraft in sight in one column. Beside the inputs the result does that itself.
    [AvaloniaTheory]
    [InlineData(412, 915, true)]
    [InlineData(1280, 800, false)]
    public void The_seilwinde_result_bar_shows_while_typing_only_in_one_column(int width, int height, bool shows)
    {
        var phone = Open(SeilwindeModule.HelperId, width, height);
        Assert.Equal(shows, Named(phone, "Ergebnisleiste").IsEffectivelyVisible);

        Type(phone);

        Assert.Equal(shows, Named(phone, "Ergebnisleiste").IsEffectivelyVisible);
    }

    // After ZURÜCKSETZEN both buttons show, and neither may lie on the other.
    [AvaloniaTheory]
    [InlineData(412, 915)]
    [InlineData(915, 412)]
    [InlineData(1280, 800)]
    public void The_seilwinde_stacks_rueckgaengig_above_zuruecksetzen_across_the_whole_width(int width, int height)
    {
        var phone = Open(SeilwindeModule.HelperId, width, height);
        var command = ((Button)Named(phone, "ResetButton")).Command;
        Assert.NotNull(command);
        command.Execute(null);
        PhoneRender.Settle();
        phone.Capture($"seilwinde-{width}-undo.png");

        var undo = Place(phone, "UndoButton");
        var reset = Place(phone, "ResetButton");

        Assert.True(reset.Y >= undo.Bottom, $"ZURÜCKSETZEN is at {reset.Y}, RÜCKGÄNGIG ends at {undo.Bottom}.");
        Assert.Equal(undo.Width, reset.Width, precision: 0);
    }

    private static TheoryData<string, int, int> Each(params (int Width, int Height)[] windows) => Each(Rechner.Keys, windows);

    private static TheoryData<string, int, int> Each(IEnumerable<string> helperIds, params (int Width, int Height)[] windows)
    {
        var data = new TheoryData<string, int, int>();
        foreach (var id in helperIds)
        {
            foreach (var (width, height) in windows)
            {
                data.Add(id, width, height);
            }
        }

        return data;
    }

    private static PhoneRender Open(string helperId, int width, int height, double scale = 1)
    {
        var phone = new PhoneRender();
        phone.Window.Width = width;
        phone.Window.Height = height;
        phone.Shell.TextSize.SystemScale = scale;
        phone.Shell.Open(helperId);
        Fill(phone.Shell.Current);
        PhoneRender.Settle();
        return phone;
    }

    private static void Fill(object? page)
    {
        switch (page)
        {
            case SchaummittelViewModel schaum:
                schaum.Verschaeumungszahl.Text = "75";
                schaum.Laenge.Text = "10";
                schaum.Breite.Text = "5";
                schaum.Hoehe.Text = "3";
                break;
            case SandsackViewModel sandsack:
                sandsack.Laenge.Text = "50";
                sandsack.Hoehe.Text = "0,6";
                sandsack.Helfer.Text = "20";
                break;
            case StrahlenschutzViewModel strahlen:
                strahlen.IsTkz = true;
                strahlen.Tkz.Text = "2,5";
                strahlen.TkzAbstand.Text = "5";
                break;
            case BaustoffeViewModel holz:
                holz.Breite.Text = "14";
                holz.Hoehe.Text = "24";
                holz.Brenndauer.Text = "30";
                break;
            case SeilwindeViewModel winde:
                winde.Gewicht.Text = "1,5";
                winde.Neigung.Text = "6";
                winde.Nennzugkraft.Text = "16";
                break;
            case SchneelastViewModel schnee:
                schnee.Probe1.Text = "0,62";
                schnee.Probe2.Text = "0,70";
                schnee.Probe3.Text = "0,81";
                schnee.Durchmesser.Text = "10";
                schnee.Eis.Text = "1";
                schnee.Neigung.Text = "20";
                schnee.Grundflaeche.Text = "240";
                schnee.Statik.Text = "1,5";
                break;
            case WasserfoerderungViewModel wasser:
                wasser.Einstellungen.Eingangsdruck.Text = "2";
                break;
            default:
                throw new InvalidOperationException($"{page} is not a Rechner.");
        }
    }

    private static void Type(PhoneRender phone)
    {
        phone.Window.GetVisualDescendants().OfType<TextBox>().Last(t => t.IsEffectivelyVisible).Focus();
        Assert.IsType<ShellView>(phone.Window.Content).MakeRoomForKeyboard(Keyboard);
        PhoneRender.Settle();
    }

    private static void CloseKeyboard(PhoneRender phone)
    {
        Assert.IsType<ShellView>(phone.Window.Content).MakeRoomForKeyboard(0);
        PhoneRender.Settle();
    }

    // PLANEN and ABFAHREN of the Wasserförderung use the same names: the one on screen is meant. A
    // control that is hidden everywhere has to be the only one of its name.
    private static Control Named(PhoneRender phone, string name)
    {
        var named = phone.Window.GetVisualDescendants().OfType<Control>().Where(c => c.Name == name).ToList();
        return named.SingleOrDefault(c => c.IsEffectivelyVisible) ?? named.Single();
    }

    private static Rect Place(PhoneRender phone, string name)
    {
        var control = Named(phone, name);
        var at = control.TranslatePoint(default, phone.Window)
            ?? throw new InvalidOperationException($"{name} is not in the window.");
        return new Rect(at, control.Bounds.Size);
    }
}
