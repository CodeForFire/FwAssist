using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FwAssist.Helpers.Wasserfoerderung.Ui;

/// <summary>
/// The question that takes the place of a delete button at the end of a page. It is taller than the
/// button, so it scrolls itself into view when it opens, and again when the user comes back to it
/// from another tab or the overview (#312). Its first button, the one that deletes nothing, gets the
/// focus.
/// </summary>
public sealed class Loeschfrage : Border
{
    // Its own IsVisible does not change when the page around it is hidden and shown again, and
    // Avalonia keeps the event for the effective visibility to itself.
    private List<Visual> _beobachtet = [];

    protected override Type StyleKeyOverride => typeof(Border);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _beobachtet = this.GetSelfAndVisualAncestors().ToList();
        foreach (var visual in _beobachtet)
        {
            visual.PropertyChanged += OnSichtbarkeitChanged;
        }

        ZeigeNachLayout();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        foreach (var visual in _beobachtet)
        {
            visual.PropertyChanged -= OnSichtbarkeitChanged;
        }

        _beobachtet = [];
        base.OnDetachedFromVisualTree(e);
    }

    private void OnSichtbarkeitChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && e.GetNewValue<bool>())
        {
            ZeigeNachLayout();
        }
    }

    // After the layout the change causes: before it the question has no place yet.
    private void ZeigeNachLayout() => Dispatcher.UIThread.Post(Zeige, DispatcherPriority.Loaded);

    private void Zeige()
    {
        if (!IsEffectivelyVisible)
        {
            return;
        }

        var antworten = this.GetVisualDescendants().OfType<Button>().ToList();
        antworten.FirstOrDefault()?.Focus(NavigationMethod.Unspecified);
        this.BringIntoView();

        // A question taller than the page shows its beginning; the answers at its end matter more.
        antworten.LastOrDefault()?.BringIntoView();
    }
}
