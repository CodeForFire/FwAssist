using FwAssist.Ui;

namespace FwAssist.Helpers.Seilwinde.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class SeilwindeViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<SeilwindeViewModel>(() => new SeilwindeView());
    }
}
