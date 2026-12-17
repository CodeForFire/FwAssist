using FwAssist.Ui;

namespace FwAssist.Helpers.Tuis.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class TuisViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<TuisViewModel>(() => new TuisView());
    }
}
