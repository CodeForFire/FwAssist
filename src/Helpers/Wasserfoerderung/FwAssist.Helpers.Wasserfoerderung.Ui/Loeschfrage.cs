using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FwAssist.Helpers.Wasserfoerderung.Ui;

/// <summary>
/// The question that takes the place of a delete button at the end of a page. It is taller than the
/// button, so it scrolls itself into view when it opens (#312). Its first button, the one that
/// deletes nothing, gets the focus.
/// </summary>
public sealed class Loeschfrage : Border
{
    protected override Type StyleKeyOverride => typeof(Border);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && change.GetNewValue<bool>())
        {
            // After the layout the change causes: before it the question has no place yet.
            Dispatcher.UIThread.Post(Zeige, DispatcherPriority.Loaded);
        }
    }

    private void Zeige()
    {
        var antworten = this.GetVisualDescendants().OfType<Button>().ToList();
        antworten.FirstOrDefault()?.Focus(NavigationMethod.Unspecified);
        this.BringIntoView();

        // A question taller than the page shows its beginning; the answers at its end matter more.
        antworten.LastOrDefault()?.BringIntoView();
    }
}
