using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FwAssist.Helpers.Schneelast.Ui;

public partial class SchneelastView : UserControl
{
    public SchneelastView() => InitializeComponent();

    // Each tab is its own page, so it starts at its first line. With two panes the panes scroll, not the form.
    private void OnSeiteChanged(object? sender, RoutedEventArgs e)
    {
        Scroller.Offset = Vector.Zero;
        Eingaben.Offset = Vector.Zero;
        Ergebnisse.Offset = Vector.Zero;
    }
}
