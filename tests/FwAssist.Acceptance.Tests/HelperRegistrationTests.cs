using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Composition;
using FwAssist.Helpers.Stoppuhr;
using FwAssist.Helpers.Stoppuhr.Tests;
using FwAssist.Testing;

namespace FwAssist.Acceptance.Tests;

// The three places a helper is registered -- CompositionRoot.Modules, CompositionRoot.RegisterViews
// and an activity-alias in the Android manifest -- have to agree. A helper missing from the
// manifest has no launcher icon; an alias whose helper is gone opens the home screen forever.
public class HelperRegistrationTests
{
    private const string AliasPrefix = "de.codeforfire.fwassist.launcher.";
    private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

    private static List<XElement> Aliases() =>
        XDocument.Load(Path.Join(AppContext.BaseDirectory, "AndroidManifest.xml"))
            .Descendants("activity-alias")
            .ToList();

    [Fact]
    public void Every_helper_has_exactly_one_launcher_alias_and_every_alias_a_helper()
    {
        var aliasIds = Aliases()
            .Select(a => (string?)a.Attribute(Android + "name") ?? string.Empty)
            .Select(n => n.StartsWith(AliasPrefix, StringComparison.Ordinal) ? n[AliasPrefix.Length..] : "(bad name) " + n)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(CompositionRoot.Modules.Select(m => m.Id).Order(StringComparer.Ordinal), aliasIds);
    }

    [Fact]
    public void Each_alias_targets_the_main_activity_and_is_labelled_with_the_helper_title()
    {
        foreach (var module in CompositionRoot.Modules)
        {
            var alias = Aliases().Single(a => (string?)a.Attribute(Android + "name") == AliasPrefix + module.Id);
            Assert.Equal("de.codeforfire.fwassist.MainActivity", (string?)alias.Attribute(Android + "targetActivity"));
            Assert.Equal(module.Title, (string?)alias.Attribute(Android + "label"));
            Assert.Equal("@drawable/ic_helper_" + module.Id, (string?)alias.Attribute(Android + "icon"));
        }
    }

    [Fact]
    public void Helper_ids_are_unique_lower_case_ascii()
    {
        var ids = CompositionRoot.Modules.Select(m => m.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.All(ids, id => Assert.Matches("^[a-z][a-z0-9]*$", id));
    }

    [Fact]
    public void Every_helper_is_listed_under_one_of_the_categories()
    {
        Assert.All(CompositionRoot.Modules, m => Assert.Contains(m.Category, HelperCategory.All));
    }

    [Fact]
    public void Category_ids_are_unique_lower_case_ascii()
    {
        var ids = HelperCategory.All.Select(c => c.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.All(ids, id => Assert.Matches("^[a-z][a-z0-9]*$", id));
    }

    // The home screen puts a group where its first helper stands, so the shipped order keeps each
    // category's helpers together; otherwise a helper would show up far from where it is listed here.
    [Fact]
    public void The_shipped_order_keeps_each_categorys_helpers_together_brand_first()
    {
        var categories = CompositionRoot.Modules.Select(m => m.Category).ToList();
        var runs = categories.Where((c, i) => i == 0 || c != categories[i - 1]).ToList();

        Assert.Equal([HelperCategory.Brand, HelperCategory.Thl, HelperCategory.Gefahrgut, HelperCategory.Allgemein], runs);
    }

    [AvaloniaFact]
    public void Every_helper_page_has_a_registered_view()
    {
        var services = new HelperServices(new FakeTimeProvider(), new ManualTicker(), Documents: new FakeShareShelf(), DocumentViewer: new FakeDocumentViewer());

        foreach (var module in CompositionRoot.Modules)
        {
            var page = module.CreateViewModel(services);
            Assert.True(FwAssist.Ui.App.Views.Has(page.GetType()), $"{module.Title} has no view registered");
        }
    }

    // Killed with a Stoppuhr running, the app may come back on the overview or in another helper.
    // The Zeitmarken still have to ring and the screen has to stay on (#129).
    [Fact]
    public void A_stoppuhr_that_was_running_runs_on_from_the_start_of_the_app_not_from_its_page()
    {
        var time = new FakeTimeProvider();
        var deviceOnly = new InMemoryHelperSettings();
        new StoppuhrViewModel(time, new ManualTicker(), runSettings: deviceOnly).StartStopCommand.Execute(null);
        time.Advance(TimeSpan.FromSeconds(20));
        var ticker = new ManualTicker();
        var awake = new FakeScreenAwake();

        var shell = CompositionRoot.CreateShell(
            new HelperServices(time, ticker, DeviceOnlySettings: deviceOnly, Awake: awake),
            new FakeLauncherIcons(),
            new FakeExternalLinks(),
            "0.1.0").PastDisclaimer();

        Assert.True(shell.IsHome);
        Assert.Equal(1, ticker.SubscriberCount);
        Assert.Equal([StoppuhrModule.HelperId], awake.Holders);

        shell.Open(StoppuhrModule.HelperId);

        Assert.Equal("00:20", Assert.IsType<StoppuhrViewModel>(shell.Current).Display);
        Assert.Equal(1, ticker.SubscriberCount);
    }

    [Fact]
    public void Without_a_running_stoppuhr_no_helper_is_created_before_it_is_opened()
    {
        var time = new FakeTimeProvider();
        var deviceOnly = new InMemoryHelperSettings();
        var stopped = new StoppuhrViewModel(time, new ManualTicker(), runSettings: deviceOnly);
        stopped.StartStopCommand.Execute(null);
        stopped.StartStopCommand.Execute(null);
        var ticker = new ManualTicker();
        var awake = new FakeScreenAwake();

        _ = CompositionRoot.CreateShell(
            new HelperServices(time, ticker, DeviceOnlySettings: deviceOnly, Awake: awake),
            new FakeLauncherIcons(),
            new FakeExternalLinks(),
            "0.1.0");

        Assert.Equal(0, ticker.SubscriberCount);
        Assert.False(awake.IsOn);
    }

    // A phone updated from before #228 still has the measurements in the settings Android backs up.
    // So may the Einsatzstelle. They have to leave it when the app starts, not when their helper is
    // first opened (#237).
    [Fact]
    public void Einsatz_data_left_in_the_backup_moves_to_the_phone_at_startup_without_opening_its_helper()
    {
        var helpers = CompositionRoot.Modules.Where(m => m.DeviceOnlyKeys.Count > 0).Select(m => m.Id).ToList();
        Assert.Equal(["schaummittel", "baustoffe", "hydranten", "sandsack", "schneelast", "seilwinde", "strahlenschutz"], helpers);

        var keys = CompositionRoot.Modules.SelectMany(m => m.DeviceOnlyKeys).ToList();
        Assert.Contains("sandsack.laenge", keys);
        var backedUp = new InMemoryHelperSettings();
        var deviceOnly = new InMemoryHelperSettings();
        foreach (var key in keys)
        {
            backedUp.Set(key, "12");
        }

        backedUp.Set("seilwinde.nennzugkraft", "50");
        deviceOnly.Set("baustoffe.breite", "9");

        var shell = CompositionRoot.CreateShell(
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), backedUp, DeviceOnlySettings: deviceOnly),
            new FakeLauncherIcons(),
            new FakeExternalLinks(),
            "0.1.0").PastDisclaimer();

        Assert.True(shell.IsHome);
        Assert.All(keys, key => Assert.Equal(string.Empty, backedUp.Get(key)));
        Assert.All(keys.Where(k => k != "baustoffe.breite"), key => Assert.Equal("12", deviceOnly.Get(key)));
        Assert.Equal("9", deviceOnly.Get("baustoffe.breite"));
        Assert.Equal("50", backedUp.Get("seilwinde.nennzugkraft"));
    }

    // The web app leaves the Dokumente out. What is left out is not on the overview, and nothing of
    // it is touched: its keys stay where they are.
    [Fact]
    public void A_head_can_leave_a_helper_out_and_do_without_launcher_icons()
    {
        var backedUp = new InMemoryHelperSettings();
        backedUp.Set("sandsack.laenge", "12");
        var left = CompositionRoot.Modules.Where(m => m.Id != "sandsack").ToList();

        var shell = CompositionRoot.CreateShell(
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), backedUp, DeviceOnlySettings: new InMemoryHelperSettings()),
            launcherIcons: null,
            new FakeExternalLinks(),
            "0.1.0",
            left).PastDisclaimer();

        shell.Open("sandsack");
        Assert.True(shell.IsHome);
        shell.Open("schneelast");
        Assert.False(shell.IsHome);
        Assert.Equal("12", backedUp.Get("sandsack.laenge"));
        Assert.Null(backedUp.Get(LauncherIconsSection.KnownKey));
    }
}
