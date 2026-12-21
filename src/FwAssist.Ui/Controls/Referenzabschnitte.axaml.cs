using Avalonia.Controls;

namespace FwAssist.Ui.Controls;

/// <summary>
/// The sections of a helper's reference page, given as <c>ReferenzAbschnitt</c>s through
/// <see cref="ItemsControl.ItemsSource"/>. The class <c>long-keys</c> sets keys of several words
/// as body text that wraps, as Strahlenschutz's are. A section with a drawing needs the view to
/// keep its template among its resources (see <see cref="ZeichnungControl"/>).
/// </summary>
public sealed partial class Referenzabschnitte : ItemsControl
{
    public Referenzabschnitte() => InitializeComponent();

    // The theme styles an ItemsControl by its own type.
    protected override Type StyleKeyOverride => typeof(ItemsControl);
}
