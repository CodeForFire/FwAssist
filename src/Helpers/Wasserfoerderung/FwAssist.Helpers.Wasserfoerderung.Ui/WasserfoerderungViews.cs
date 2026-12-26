using FwAssist.Ui;

namespace FwAssist.Helpers.Wasserfoerderung.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class WasserfoerderungViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<WasserfoerderungViewModel>(() => new WasserfoerderungView());
    }
}
