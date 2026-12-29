using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FwAssist.Helpers.Wasserfoerderung.Ui;

/// <summary>
/// Lets a page start at its beginning when it takes the place of another one: the first thing on it
/// that takes the focus gets it. The button that opened the page is gone, so TalkBack would name what
/// last had the focus, though it is hidden, and start again at the title bar (#328). Coming back to a
/// page over the tabs is no opening: there the tab keeps the focus. The page of the map starts below
/// the map: TalkBack names the map when it gets the focus, but does not go to it.
/// </summary>
public static class Seitenanfang
{
    public static readonly AttachedProperty<bool> NimmtFokusProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("NimmtFokus", typeof(Seitenanfang));

    /// <summary>Marks the part a page starts with, where that is not its first one.</summary>
    public static readonly AttachedProperty<bool> IstAnfangProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IstAnfang", typeof(Seitenanfang));

    static Seitenanfang() => Visual.IsVisibleProperty.Changed.AddClassHandler<Control>((seite, e) =>
    {
        if (e.GetNewValue<bool>() && seite.IsSet(NimmtFokusProperty))
        {
            // After the layout the change causes: before it nothing on the page is visible yet.
            Dispatcher.UIThread.Post(() => Zeige(seite), DispatcherPriority.Loaded);
        }
    });

    public static bool GetNimmtFokus(Control seite)
    {
        ArgumentNullException.ThrowIfNull(seite);
        return seite.GetValue(NimmtFokusProperty);
    }

    public static void SetNimmtFokus(Control seite, bool value)
    {
        ArgumentNullException.ThrowIfNull(seite);
        seite.SetValue(NimmtFokusProperty, value);
    }

    public static bool GetIstAnfang(Control teil)
    {
        ArgumentNullException.ThrowIfNull(teil);
        return teil.GetValue(IstAnfangProperty);
    }

    public static void SetIstAnfang(Control teil, bool value)
    {
        ArgumentNullException.ThrowIfNull(teil);
        teil.SetValue(IstAnfangProperty, value);
    }

    private static void Zeige(Control seite)
    {
        if (!GetNimmtFokus(seite) || !seite.IsEffectivelyVisible)
        {
            return;
        }

        var anfang = seite.GetVisualDescendants().OfType<Control>().FirstOrDefault(GetIstAnfang) ?? seite;
        anfang.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(e => e.Focusable && e.IsEffectivelyVisible)?.Focus(NavigationMethod.Unspecified);

        // The focus brings only what has it into view, not the edge of the card around it, and not the
        // second of two panes.
        foreach (var liste in anfang.GetVisualDescendants().OfType<ScrollViewer>())
        {
            liste.ScrollToHome();
        }
    }
}
