using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FwAssist.Helpers.Motorsaege.Ui;

public partial class MotorsaegeView : UserControl
{
    public MotorsaegeView() => InitializeComponent();

    // Each tab is its own page, so it starts at its first line.
    private void OnSeiteChanged(object? sender, RoutedEventArgs e) => Scroller.Offset = Vector.Zero;
}
