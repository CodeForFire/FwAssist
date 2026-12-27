using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Baustoffe;
using FwAssist.Helpers.Baustoffe.Ui;
using FwAssist.Helpers.DekonPlatz;
using FwAssist.Helpers.DekonPlatz.Ui;
using FwAssist.Helpers.Dokumente;
using FwAssist.Helpers.Dokumente.Ui;
using FwAssist.Helpers.Elektro;
using FwAssist.Helpers.Elektro.Ui;
using FwAssist.Helpers.Erstmassnahmen;
using FwAssist.Helpers.Erstmassnahmen.Ui;
using FwAssist.Helpers.Funkalphabet;
using FwAssist.Helpers.Funkalphabet.Ui;
using FwAssist.Helpers.Hydranten;
using FwAssist.Helpers.Hydranten.Ui;
using FwAssist.Helpers.Kennzeichnungen;
using FwAssist.Helpers.Kennzeichnungen.Ui;
using FwAssist.Helpers.Motorsaege;
using FwAssist.Helpers.Motorsaege.Ui;
using FwAssist.Helpers.RthLandeplatz;
using FwAssist.Helpers.RthLandeplatz.Ui;
using FwAssist.Helpers.Sandsack;
using FwAssist.Helpers.Sandsack.Ui;
using FwAssist.Helpers.Schaummittel;
using FwAssist.Helpers.Schaummittel.Ui;
using FwAssist.Helpers.Schneelast;
using FwAssist.Helpers.Schneelast.Ui;
using FwAssist.Helpers.Seilwinde;
using FwAssist.Helpers.Seilwinde.Ui;
using FwAssist.Helpers.Stoppuhr;
using FwAssist.Helpers.Stoppuhr.Ui;
using FwAssist.Helpers.Strahlenschutz;
using FwAssist.Helpers.Strahlenschutz.Ui;
using FwAssist.Helpers.Tuis;
using FwAssist.Helpers.Tuis.Ui;
using FwAssist.Helpers.Wasserfoerderung;
using FwAssist.Helpers.Wasserfoerderung.Ui;
using FwAssist.Helpers.Zmz;
using FwAssist.Helpers.Zmz.Ui;
using FwAssist.Ui;

namespace FwAssist.Composition;

/// <summary>
/// Wiring by hand, as in Lagebuch: no container. Adding a helper means one line in
/// <see cref="Modules"/>, one in <see cref="RegisterViews"/>, and its alias in the manifest.
/// </summary>
public static class CompositionRoot
{
    /// <summary>
    /// Every helper, in the order the home screen lists them. The home screen groups them by
    /// category, each group where its first helper stands, so a category's helpers stay together
    /// here: Brand, THL, Gefahrgut / CBRN, Allgemein.
    /// </summary>
    public static IReadOnlyList<IHelperModule> Modules { get; } =
    [
        new SchaummittelModule(),
        new BaustoffeModule(),
        new HydrantenModule(),
        new WasserfoerderungModule(),
        new RthLandeplatzModule(),
        new SandsackModule(),
        new SchneelastModule(),
        new SeilwindeModule(),
        new MotorsaegeModule(),
        new ElektroModule(),
        new ErstmassnahmenModule(),
        new KennzeichnungenModule(),
        new TuisModule(),
        new StrahlenschutzModule(),
        new DekonPlatzModule(),
        new StoppuhrModule(),
        new FunkalphabetModule(),
        new ZmzModule(),
        new DokumenteModule(),
    ];

    public static void RegisterViews(ViewRegistry views)
    {
        ArgumentNullException.ThrowIfNull(views);
        StoppuhrViews.Register(views);
        FunkalphabetViews.Register(views);
        SchaummittelViews.Register(views);
        RthLandeplatzViews.Register(views);
        DekonPlatzViews.Register(views);
        HydrantenViews.Register(views);
        KennzeichnungenViews.Register(views);
        StrahlenschutzViews.Register(views);
        SandsackViews.Register(views);
        DokumenteViews.Register(views);
        ZmzViews.Register(views);
        TuisViews.Register(views);
        ErstmassnahmenViews.Register(views);
        SeilwindeViews.Register(views);
        SchneelastViews.Register(views);
        MotorsaegeViews.Register(views);
        ElektroViews.Register(views);
        BaustoffeViews.Register(views);
        WasserfoerderungViews.Register(views);
    }

    /// <param name="services">The platform services.</param>
    /// <param name="launcherIcons">The helpers' own icons; null where the platform has none, as in a browser.</param>
    /// <param name="externalLinks">Opens a web page.</param>
    /// <param name="appVersion">What INFO shows as the version.</param>
    /// <param name="modules">The helpers of this head; null takes every one of <see cref="Modules"/>.</param>
    public static ShellViewModel CreateShell(
        HelperServices services,
        ILauncherIcons? launcherIcons,
        IExternalLinks externalLinks,
        string appVersion,
        IReadOnlyList<IHelperModule>? modules = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        modules ??= Modules;

        // Before any page opens: a measurement an older version left in the backed-up settings must
        // not wait there until its Rechner is opened (#237).
        if (services.Settings is { } backedUp && services.DeviceOnlySettings is { } deviceOnly)
        {
            HelperSettingsMigration.MoveOutOfBackup(backedUp, deviceOnly, modules.SelectMany(m => m.DeviceOnlyKeys));
        }

        // Before any page opens too: a helper an update brought gets its icon as the user chose
        // for new helpers, and with every icon turned off none is on the launcher.
        if (launcherIcons is not null && services.Settings is { } settings)
        {
            LauncherIconsSection.ApplyAtStart(modules, launcherIcons, settings);
        }

        var shell = new ShellViewModel(modules, services, launcherIcons, externalLinks, appVersion);

        // A Stoppuhr that was running when Android killed the process runs on from the start, not
        // from the moment its page is opened: its Zeitmarken ring and it holds the screen (#129).
        if (StoppuhrViewModel.IsRunKept(services.DeviceOnlySettings))
        {
            shell.Prepare(StoppuhrModule.HelperId);
        }

        return shell;
    }
}
