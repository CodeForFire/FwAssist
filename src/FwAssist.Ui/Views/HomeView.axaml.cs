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
        Tiles.ScrollChanged -= OnTilesScrolled;
        base.OnDetachedFromVisualTree(e);
    }

    // Not before the first layout: an offset set against an empty extent is coerced to the top.
    // Scrolling is listened to only from here on, or that first layout would store the top.
    private void OnTilesLaidOut(object? sender, EventArgs e)
    {
        if (DataContext is not HomeViewModel home || Tiles.Extent.Height <= 0)
        {
            return;
        }

        Tiles.LayoutUpdated -= OnTilesLaidOut;
        Tiles.Offset = new Vector(0, home.ScrollOffset);
        Tiles.ScrollChanged += OnTilesScrolled;
    }

    private void OnTilesScrolled(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is HomeViewModel home)
        {
            home.ScrollOffset = Tiles.Offset.Y;
        }
    }
}
