using FwAssist.Ui;

namespace FwAssist.Helpers.Elektro.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class ElektroViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<ElektroViewModel>(() => new ElektroView());
    }
}
