using FwAssist.Ui;

namespace FwAssist.Helpers.Schneelast.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class SchneelastViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<SchneelastViewModel>(() => new SchneelastView());
    }
}
