using FwAssist.Ui;

namespace FwAssist.Helpers.Baustoffe.Ui;

/// <summary>Tells the shell which view shows which of this helper's view models.</summary>
public static class BaustoffeViews
{
    public static void Register(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        views.Register<BaustoffeViewModel>(() => new BaustoffeView());
    }
}
