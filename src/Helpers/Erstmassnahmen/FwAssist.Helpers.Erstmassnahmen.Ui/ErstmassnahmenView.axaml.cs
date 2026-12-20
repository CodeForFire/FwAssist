using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FwAssist.Helpers.Erstmassnahmen.Ui;

public partial class ErstmassnahmenView : UserControl
{
    public ErstmassnahmenView() => InitializeComponent();

    // Each tab is its own page, so it starts at its first line.
    private void OnSeiteChanged(object? sender, RoutedEventArgs e) => Scroller.Offset = Vector.Zero;
}
