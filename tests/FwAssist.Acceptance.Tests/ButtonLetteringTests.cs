using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using FwAssist.Composition;
using FwAssist.Helpers.Stoppuhr;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// A label written as a TextBlock inside a button, so TalkBack reads the button once (#225) or the
// label wraps at a large text size (#252), took the plain text style of the theme: ANRUFEN in ZMZ
// and TUIS and the Stoppuhr's Zeitvorgaben lost the button's lettering and colour, which a label
// given as plain Content keeps. A label's TextBlock with no class of its own looks like the
// control it labels.
public class ButtonLetteringTests
{
    [AvaloniaFact]
    public void A_label_inside_a_button_has_the_buttons_font_size_and_colour()
    {
        var phone = new PhoneRender();
        var problems = new List<string>();

        problems.AddRange(Unlike(phone).Select(p => "Übersicht: " + p));
        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            var tabs = phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab")).ToList();
            if (tabs.Count == 0)
            {
                problems.AddRange(Unlike(phone).Select(p => $"{module.Title}: {p}"));
            }

            foreach (var tab in tabs)
            {
                tab.IsChecked = true;
                PhoneRender.Settle();
                problems.AddRange(Unlike(phone).Select(p => $"{module.Title}, {tab.Content}: {p}"));
            }

            tabs.FirstOrDefault()?.IsChecked = true;
            phone.Shell.GoHome();
        }

        EinstellungenTabs.Visit(phone, page => problems.AddRange(Unlike(phone).Select(p => $"{page}: {p}")));

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct()));
    }

    // While the Stoppuhr runs its Zeitvorgaben are locked, and their labels were greyed as plain
    // Content is; a label written as a TextBlock stayed bright, so a locked choice looked open.
    [AvaloniaFact]
    public void A_locked_zeitvorgabe_is_greyed_as_its_radio_button_draws_it()
    {
        var phone = new PhoneRender();
        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        var chip = phone.Window.GetVisualDescendants().OfType<RadioButton>().First(r => r.GroupName == "Vorgabe");
        var label = Assert.IsType<TextBlock>(Assert.IsType<SilentContent>(chip.Content).Child);
        var open = label.Foreground;

        Assert.IsType<StoppuhrViewModel>(phone.Shell.Current).StartStopCommand.Execute(null);
        PhoneRender.Settle();

        Assert.False(chip.IsEffectivelyEnabled);
        var presenter = label.FindAncestorOfType<ContentPresenter>();
        Assert.NotNull(presenter);
        Assert.True(SameColour(label.Foreground, presenter.Foreground), $"{label.Foreground} not {presenter.Foreground}");
        Assert.False(SameColour(label.Foreground, open), "a locked Zeitvorgabe looks as an open one does");
    }

    // The theme's rule is a default, as plain Content's lettering is: a view that styles its own
    // labels, as ZMZ does its Lagen, keeps what it set.
    [AvaloniaFact]
    public void A_views_own_label_style_wins_over_the_button_lettering()
    {
        var label = new TextBlock { Text = "EIGENE" };
        var panel = new StackPanel { Children = { new Button { Content = new SilentContent { Child = label } } } };
        panel.Styles.Add(new Style(x => x.OfType<Button>().Child().OfType<SilentContent>().Child().OfType<TextBlock>())
        {
            Setters = { new Setter(TextBlock.FontSizeProperty, 31.0) },
        });
        var window = new Window { Content = panel };
        window.Show();
        PhoneRender.Settle();

        Assert.Equal(31.0, label.FontSize, precision: 2);
        window.Close();
    }

    private static IEnumerable<string> Unlike(PhoneRender phone)
    {
        // A list entry's title is body text on purpose; a switch row is not a button's label.
        foreach (var control in phone.Window.GetVisualDescendants().OfType<ContentControl>()
                     .Where(c => ((c is Button && !c.Classes.Contains("entry")) || c is RadioButton) && c.IsEffectivelyVisible))
        {
            var label = control.Content switch
            {
                TextBlock text => text,
                SilentContent { Child: TextBlock text } => text,
                _ => null,
            };
            if (label is null || string.IsNullOrEmpty(label.Text))
            {
                continue;
            }

            // Plain Content is drawn by the control's ContentPresenter, in its font, size and colour.
            if (label.FindAncestorOfType<ContentPresenter>() is not { } presenter || !ReferenceEquals(presenter.TemplatedParent, control))
            {
                yield return $"{control.GetType().Name} \"{label.Text}\": not inside its own ContentPresenter";
                continue;
            }

            var differs = new List<string>();
            if (!Own(label, TextBlock.FontFamilyProperty) && !Equals(label.FontFamily, presenter.FontFamily))
            {
                differs.Add($"font {label.FontFamily} not {presenter.FontFamily}");
            }

            if (!Own(label, TextBlock.FontSizeProperty) && Math.Abs(label.FontSize - presenter.FontSize) > 0.01)
            {
                differs.Add($"size {label.FontSize} not {presenter.FontSize}");
            }

            if (!Own(label, TextBlock.ForegroundProperty) && !SameColour(label.Foreground, presenter.Foreground))
            {
                differs.Add($"colour {label.Foreground} not {presenter.Foreground}");
            }

            if (differs.Count > 0)
            {
                yield return $"{control.GetType().Name} \"{label.Text}\": {string.Join(", ", differs)}";
            }
        }
    }

    // Set on the label itself: that is the view's choice.
    private static bool Own(TextBlock label, AvaloniaProperty property) =>
        label.GetDiagnostic(property).Priority == BindingPriority.LocalValue;

    private static bool SameColour(IBrush? a, IBrush? b) =>
        ReferenceEquals(a, b) || (a is ISolidColorBrush x && b is ISolidColorBrush y && x.Color == y.Color && Math.Abs(x.Opacity - y.Opacity) < 0.001);
}
