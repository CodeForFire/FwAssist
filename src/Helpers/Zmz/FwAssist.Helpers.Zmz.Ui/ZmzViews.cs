using FwAssist.Ui;

namespace FwAssist.Helpers.Zmz.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class ZmzViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<ZmzViewModel>(() => new ZmzView());
    }
}
