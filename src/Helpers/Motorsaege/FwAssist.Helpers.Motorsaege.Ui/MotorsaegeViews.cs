using FwAssist.Ui;

namespace FwAssist.Helpers.Motorsaege.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class MotorsaegeViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<MotorsaegeViewModel>(() => new MotorsaegeView());
    }
}
