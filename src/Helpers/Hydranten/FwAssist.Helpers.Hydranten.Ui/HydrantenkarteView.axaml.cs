using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using FwAssist.AppLogic.Services.Map;
using FwAssist.Ui.Controls;
using FwAssist.Ui.Map;

namespace FwAssist.Helpers.Hydranten.Ui;

public partial class HydrantenkarteView : UserControl
{
    /// <summary>
    /// What the map keeps of an upright page's height, in dp, as long as the actions leave it: room for
    /// its four buttons, 48 dp each, with their spacing and margin.
    /// </summary>
    public const double MapShare = 264;

    /// <summary>The least the hydrant's card or the list gets: two rows, so it can still be scrolled.</summary>
    public const double LeastPanel = 112;

    // The panel's margin above and below, and the actions' own above them.
    private const double Around = 12 + 12 + 8;

    /// <summary>
    /// From the page's height, the height of the actions under the list and the page's width: the most
    /// the hydrant's card or the list of the nearest may take. Past that they scroll. Beside the map
    /// there is no height to leave to it (#337).
    /// </summary>
    public static readonly IMultiValueConverter PanelRoom = new FuncMultiValueConverter<double, double>(sizes =>
    {
        var (page, actions, width) = sizes.ToArray() is [var first, var second, var third] ? (first, second, third) : (0, 0, 0);
        var share = Kartenteilung.IstQuer(new Size(width, page)) ? 0 : MapShare;
        return Math.Max(LeastPanel, page - actions - Around - share);
    });

    /// <summary>From the page's bounds: whether the panel stands beside the map, where it has room to explain it.</summary>
    public static readonly IValueConverter IstDaneben = new FuncValueConverter<Rect, bool>(page => Kartenteilung.IstQuer(page.Size));

    /// <summary>A hydrant's colour on the map, for the frame of its number in the list (#213).</summary>
    public static readonly IValueConverter SourceColour = new FuncValueConverter<WaterPoint?, IBrush?>(point => point is null ? null : WaterPointMarkers.SourceBrush(point));

    public HydrantenkarteView() => InitializeComponent();
}
