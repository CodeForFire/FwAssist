using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FwAssist.Helpers.Seilwinde.Ui;

public partial class SeilwindeView : UserControl
{
    public SeilwindeView() => InitializeComponent();

    // The result bar: scroll the page so the whole result starts at its top.
    private void ZumErgebnis(object? sender, RoutedEventArgs e)
    {
        var top = ResultPanel.TranslatePoint(default, Form)?.Y ?? 0;
        Form.Offset = new Vector(0, Form.Offset.Y + top);
    }
}
