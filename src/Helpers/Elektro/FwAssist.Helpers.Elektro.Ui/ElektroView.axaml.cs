using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FwAssist.Helpers.Elektro.Ui;

public partial class ElektroView : UserControl
{
    public ElektroView() => InitializeComponent();

    // Each tab is its own page, so it starts at its first line.
    private void OnSeiteChanged(object? sender, RoutedEventArgs e) => Scroller.Offset = Vector.Zero;
}
