using FwAssist.Ui;

namespace FwAssist.Helpers.Dokumente.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class DokumenteViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<DokumenteViewModel>(() => new DokumenteView());
    }
}
