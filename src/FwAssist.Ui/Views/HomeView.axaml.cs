using Avalonia;
using Avalonia.Controls;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Ui.Views;

public partial class HomeView : UserControl
{
    public HomeView() => InitializeComponent();

    // The shell builds this view anew on every return to the overview, so where the list was
    // scrolled to is kept by the view model and put back here (#152).
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Tiles.LayoutUpdated += OnTilesLaidOut;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Tiles.LayoutUpdated -= OnTilesLaidOut;
        Tiles.PropertyChanged -= OnTilesChanged;
        base.OnDetachedFromVisualTree(e);
    }

    // Not before the first layout: an offset set against an empty extent is coerced to the top.
    // The offset is listened to only from here on, or that first layout would store the top; and
    // as the property, because ScrollChanged waits for the next layout, which a tile tapped while
    // the list still moves never gets.
    private void OnTilesLaidOut(object? sender, EventArgs e)
    {
        if (DataContext is not HomeViewModel home || Tiles.Extent.Height <= 0)
        {
            return;
        }

        Tiles.LayoutUpdated -= OnTilesLaidOut;
        Tiles.Offset = new Vector(0, home.ScrollOffset);
        Tiles.PropertyChanged += OnTilesChanged;
    }

    private void OnTilesChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.OffsetProperty && DataContext is HomeViewModel home)
        {
            home.ScrollOffset = Tiles.Offset.Y;
        }
    }
}
