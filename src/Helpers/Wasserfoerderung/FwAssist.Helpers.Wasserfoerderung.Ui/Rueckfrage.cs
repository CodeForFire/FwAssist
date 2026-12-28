using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FwAssist.Helpers.Wasserfoerderung.Ui;

/// <summary>
/// A question that takes the place of the button that asked it. It may be taller than the button and
/// far down a page, so it scrolls itself into view when it opens, and again when the user comes back
/// to it from another tab or the overview (#312). The answer that changes nothing gets the focus:
/// the button that had it is gone, and TalkBack would start again at the title bar (#328).
/// </summary>
public sealed class Rueckfrage : Border
{
    public static readonly StyledProperty<Button?> SichereAntwortProperty =
        AvaloniaProperty.Register<Rueckfrage, Button?>(nameof(SichereAntwort));

    // Its own IsVisible does not change when the page around it is hidden and shown again, and
    // Avalonia keeps the event for the effective visibility to itself.
    private List<Visual> _beobachtet = [];

    /// <summary>The answer that changes nothing.</summary>
    [ResolveByName]
    public Button? SichereAntwort
    {
        get => GetValue(SichereAntwortProperty);
        set => SetValue(SichereAntwortProperty, value);
    }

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

        SichereAntwort?.Focus(NavigationMethod.Unspecified);
        this.BringIntoView();

        // A question taller than the page shows its beginning; the answers at its end matter more.
        this.GetVisualDescendants().OfType<Button>().LastOrDefault()?.BringIntoView();
    }
}
