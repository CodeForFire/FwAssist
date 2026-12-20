using FwAssist.Ui;

namespace FwAssist.Helpers.Erstmassnahmen.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class ErstmassnahmenViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<ErstmassnahmenViewModel>(() => new ErstmassnahmenView());
    }
}
