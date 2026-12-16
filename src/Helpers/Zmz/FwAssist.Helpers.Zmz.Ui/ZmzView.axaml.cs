using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FwAssist.Helpers.Zmz.Ui;

public partial class ZmzView : UserControl
{
    public ZmzView() => InitializeComponent();

    // Each tab, and each Taschenkarte, is its own page, so it starts at its first line.
    private void OnSeiteChanged(object? sender, RoutedEventArgs e) => Scroller.Offset = Vector.Zero;

    private void OnLageChanged(object? sender, RoutedEventArgs e) => Scroller.Offset = Vector.Zero;
}
