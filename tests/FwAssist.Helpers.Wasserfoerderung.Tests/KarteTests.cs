using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.AppLogic.Tests;
using FwAssist.Testing;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

// The map, the position on it and what stands in the way of either.
public sealed class KarteTests : IDisposable
{
    private static readonly RoadEdge[] Strasse = [Way(1, 1, 2, (0, 0), (2000, 0))];

    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    [Fact]
    public void Each_kind_of_mark_has_its_own_shape_and_only_what_stands_at_the_wasserabgabe_its_label_on_the_left()
    {
        static Kartenmarke Marke(Markenart art, string text = "x") => new(At(0, 0), art, string.Empty, text);

        var arten = Enum.GetValues<Markenart>().Select(a => Marke(a)).ToList();

        Assert.Equal([true, false, false, false, false, false], arten.Select(m => m.IsEntnahme));
        Assert.Equal([false, true, false, false, false, false], arten.Select(m => m.IsPumpe));
        Assert.Equal([false, false, true, false, false, false], arten.Select(m => m.IsAbgabe));
        Assert.Equal([false, false, false, true, false, false], arten.Select(m => m.IsBehaelter));
        Assert.Equal([false, false, false, false, true, false], arten.Select(m => m.IsWegpunkt));
        Assert.Equal([true, true, false, false, true, true], arten.Select(m => m.IsTextRechts));
        Assert.False(Marke(Markenart.Wegpunkt, string.Empty).IsTextRechts);
        Assert.All(arten, m => Assert.False(m.IsGewaehlt));
    }

    [Fact]
    public void The_accuracy_is_drawn_as_a_circle_once_it_is_wider_than_the_dot()
    {
        var karte = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen.Karte;
        Assert.Empty(karte.Standort);
        karte.GeheZu(At(0, 0));
        Assert.Equal(KarteViewModel.NaheZoom, karte.Map.Zoom, precision: 6);
        var meterJePixel = karte.Meter(1, At(0, 0));

        karte.Fix = new GeoFix(At(0, 0), 10 * meterJePixel, DateTimeOffset.UnixEpoch);
        Assert.Equal(20, Assert.Single(karte.Standort).Durchmesser, precision: 3);
        karte.Fix = new GeoFix(At(0, 0), 8 * meterJePixel, DateTimeOffset.UnixEpoch);
        Assert.Equal(0, Assert.Single(karte.Standort).Durchmesser, precision: 3);

        // Zoomed in, the same metres are more pixels.
        var gemeldet = false;
        karte.PropertyChanged += (_, e) => gemeldet |= e.PropertyName == nameof(KarteViewModel.Standort);
        karte.Map.ChangeViewCommand.Execute(new MapViewChange(At(0, 0), KarteViewModel.NaheZoom + 1));
        Assert.True(gemeldet);
        Assert.Equal(32, Assert.Single(karte.Standort).Durchmesser, precision: 3);
    }

    [Fact]
    public void Going_to_a_point_never_zooms_out()
    {
        var karte = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen.Karte;
        karte.Map.ChangeViewCommand.Execute(new MapViewChange(At(0, 0), 18));

        karte.GeheZu(At(100, 0));

        Assert.Equal(18, karte.Map.Zoom, precision: 6);
        Assert.Equal(At(100, 0), karte.Map.Center);
    }

    [Fact]
    public void The_licence_line_opens_closes_and_goes_with_back()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;
        planen.Karte.QuellenZeigenCommand.Execute(null);
        Assert.True(planen.Karte.ZeigtQuellen);
        planen.Karte.QuellenZeigenCommand.Execute(null);
        Assert.False(planen.Karte.ZeigtQuellen);
        planen.Karte.QuellenZeigenCommand.Execute(null);

        Assert.True(planen.GeheZurueck());

        Assert.False(planen.Karte.ZeigtQuellen);
        Assert.True(planen.IsEinstellungen);
    }

    [Fact]
    public async Task A_pack_loaded_while_the_helper_is_open_shows_its_map_and_finds_the_route()
    {
        var planen = _aufbau.Oeffne().Planen;
        Assert.False(planen.Karte.HasMap);
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(1000, 0));
        await planen.Berechnung;
        Assert.Equal(PlanenViewModel.OhneKarteText, planen.Status);

        _aufbau.Pakete.Roads["ffb"] = new(Strasse);
        var paket = await _aufbau.Pakete.InstallAsync(FakeRegionPackLibrary.Pack("ffb", "Musterkreis"));
        await planen.Berechnung;
        Assert.True(planen.Karte.HasMap);
        Assert.Equal(Streckenplaner.OhneStrassennetzText, planen.Status);
        await _aufbau.Pakete.InstallRoadsAsync(paket, new RegionPackRoads("https://example.org/r.zip", 1, new string('b', 64)));
        await planen.Berechnung;
        _aufbau.PruefeSeite();

        Assert.True(planen.Strecke.HasPlan);
        Assert.Null(planen.Fehler);
    }

    [Fact]
    public void Without_a_position_source_planen_has_no_mein_standort_and_abfahren_says_why()
    {
        using var ohne = new Aufbau { OhneGps = true };
        var seite = ohne.Oeffne();
        Assert.False(seite.Planen.Karte.HasStandort);
        Assert.True(seite.Abfahren.Karte.HasStandort);
        seite.Planen.Karte.ZeigeStandortCommand.Execute(null);
        Assert.False(seite.Planen.SuchtStandort);

        seite.Abfahren.StartenCommand.Execute(null);

        Assert.Equal(Standortzugang.AusText, seite.Abfahren.Status);
        Assert.False(seite.Abfahren.Sucht);
    }

    [Fact]
    public void Location_switched_off_leads_to_that_page_of_android()
    {
        _aufbau.Gps.Access = LocationAccess.SwitchedOff;
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;

        planen.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.PruefeSeite();

        Assert.False(planen.SuchtStandort);
        Assert.Equal(Standortzugang.AusText, planen.Status);
        Assert.Equal("STANDORT EINSCHALTEN", planen.StatusAktion);
        planen.HandleStatusCommand.Execute(null);
        Assert.Equal((0, 1), (_aufbau.Android.AppSettings, _aufbau.Android.LocationSettings));
        Assert.Equal(Standortzugang.AusText, planen.Status);

        _aufbau.Android.Opens = false;
        planen.HandleStatusCommand.Execute(null);
        Assert.Equal(Standortzugang.FehlerText, planen.Status);

        // A tap on the map goes on without the position.
        planen.Karte.TippeCommand.Execute(At(0, 0));
        Assert.Equal(PlanenViewModel.AbgabeText, planen.Status);
        Assert.Null(planen.StatusAktion);
    }

    [Theory]
    [InlineData(false, Standortzugang.VerweigertText)]
    [InlineData(true, Standortzugang.UngefaehrText)]
    public void What_only_androids_settings_can_change_leads_there(bool isUngefaehr, string text)
    {
        _aufbau.Gps.Access = isUngefaehr ? LocationAccess.Granted : LocationAccess.Denied;
        _aufbau.Gps.IsApproximate = isUngefaehr;
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;

        planen.Karte.ZeigeStandortCommand.Execute(null);
        Assert.Equal(text, planen.Status);
        Assert.Equal("ANDROID-EINSTELLUNGEN", planen.StatusAktion);
        planen.HandleStatusCommand.Execute(null);

        Assert.Equal((1, 0), (_aufbau.Android.AppSettings, _aufbau.Android.LocationSettings));
    }

    [Fact]
    public void Without_a_way_to_androids_settings_there_is_no_button_that_does_nothing()
    {
        using var ohne = new Aufbau { OhneAndroid = true };
        ohne.Gps.Access = LocationAccess.Denied;
        var planen = ohne.MitPaket(_ => 500, Strasse).Oeffne().Planen;

        planen.Karte.ZeigeStandortCommand.Execute(null);

        Assert.Equal(Standortzugang.VerweigertText, planen.Status);
        Assert.Null(planen.StatusAktion);
    }

    [Fact]
    public void The_explanation_comes_before_android_asks_and_its_button_goes_on()
    {
        _aufbau.Gps.NeedsExplanation = true;
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;

        planen.Karte.ZeigeStandortCommand.Execute(null);
        Assert.StartsWith("MEIN STANDORT braucht den Standort", planen.Status, StringComparison.Ordinal);
        Assert.Equal("STANDORT FREIGEBEN", planen.StatusAktion);
        Assert.Equal(0, _aufbau.Gps.Starts);
        planen.HandleStatusCommand.Execute(null);
        Assert.True(planen.SuchtStandort);
        Assert.Equal(1, _aufbau.Gps.Starts);

        // Asked for anew, it is explained anew.
        planen.Verlasse();
        planen.Karte.ZeigeStandortCommand.Execute(null);
        Assert.Equal(1, _aufbau.Gps.Starts);
        Assert.NotNull(planen.StatusAktion);
    }

    [Fact]
    public void Mein_standort_keeps_the_best_position_and_gives_up_after_twenty_seconds()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;
        planen.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.Fix(100, genauigkeit: 40);
        Assert.Equal(PlanenViewModel.EntnahmeText, planen.Status);
        _aufbau.Fix(200, genauigkeit: 60);
        Assert.Equal(At(100, 0), planen.Karte.Fix?.Position);
        _aufbau.Fix(110, genauigkeit: 40);
        Assert.Equal(At(110, 0), planen.Karte.Fix?.Position);
        Assert.Equal(At(100, 0), planen.Karte.Map.Center);

        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(19));
        _aufbau.Fix(120, genauigkeit: 50);
        Assert.True(planen.SuchtStandort);
        _aufbau.Uhr.Advance(TimeSpan.FromSeconds(1));
        _aufbau.Fix(120, genauigkeit: 50);
        Assert.False(planen.SuchtStandort);
        Assert.False(_aufbau.Gps.IsRunning);

        _aufbau.Fix(300, genauigkeit: 3);
        Assert.Equal(At(110, 0), planen.Karte.Fix?.Position);
    }

    [Fact]
    public void Mein_standort_again_goes_back_there_and_looks_anew()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;
        planen.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.Fix(100, genauigkeit: 40);
        planen.Karte.GeheZu(At(900, 0));

        planen.Karte.ZeigeStandortCommand.Execute(null);
        Assert.Equal(At(100, 0), planen.Karte.Map.Center);
        Assert.NotNull(planen.Karte.Fix);
        Assert.Equal(1, _aufbau.Gps.Starts);

        _aufbau.Fix(100);
        planen.Karte.ZeigeStandortCommand.Execute(null);
        Assert.Equal(2, _aufbau.Gps.Starts);
        Assert.Null(planen.Karte.Fix);
    }

    [Fact]
    public void Going_to_the_other_tab_ends_the_search_and_forgets_the_position()
    {
        var seite = _aufbau.MitPaket(_ => 500, Strasse).Oeffne();
        seite.Planen.Karte.ZeigeStandortCommand.Execute(null);
        _aufbau.Fix(100, genauigkeit: 40);

        seite.IsAbfahren = true;

        Assert.False(seite.Planen.SuchtStandort);
        Assert.False(_aufbau.Gps.IsRunning);
        Assert.Null(seite.Planen.Karte.Fix);
        Assert.Equal("Abfahren", _aufbau.Speicher.Get("wasserfoerderung.seite"));
    }

    [Fact]
    public void The_tab_last_used_opens_and_unchecking_one_changes_nothing()
    {
        var seite = _aufbau.Oeffne();
        Assert.True(seite.IsPlanen);
        Assert.Equal("Planen", seite.AktuelleSeite);
        seite.IsPlanen = false;
        Assert.True(seite.IsPlanen);
        seite.IsAbfahren = true;
        seite.IsAbfahren = false;
        _aufbau.PruefeSeite();

        Assert.True(_aufbau.Oeffne().IsAbfahren);
        _aufbau.Speicher.Set("wasserfoerderung.seite", "7");
        Assert.True(_aufbau.Oeffne().IsPlanen);
    }

    [Fact]
    public void Back_on_planen_leaves_the_helper_when_nothing_is_recorded()
    {
        var seite = _aufbau.MitPaket(_ => 500, Strasse).Oeffne();
        seite.Planen.ZeigeKarteCommand.Execute(null);

        Assert.True(seite.TryGoBack());
        Assert.True(seite.IsPlanen);
        Assert.False(seite.TryGoBack());
        Assert.True(seite.IsPlanen);
        seite.IsAbfahren = true;
        Assert.False(seite.TryGoBack());
    }

    [Fact]
    public async Task The_next_step_and_the_result_are_read_out_on_the_map_only()
    {
        var planen = _aufbau.MitPaket(_ => 500, Strasse).Oeffne().Planen;
        planen.Karte.TippeCommand.Execute(At(0, 0));
        Assert.Empty(_aufbau.Vorleser.Said);
        planen.ZeigeKarteCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(1000, 0));
        await planen.Berechnung;

        Assert.Equal($"Schlauchstrecke {planen.Strecke.LaengeText}. {planen.Strecke.PumpenText}. {planen.Strecke.FuellenText}.", _aufbau.Vorleser.Said[^1]);
    }

    [Fact]
    public void It_works_without_any_service_of_the_phone()
    {
        var seite = new WasserfoerderungViewModel(new(new FakeTimeProvider(), new ManualTicker()));
        seite.Enter();

        seite.Abfahren.StartenCommand.Execute(null);

        Assert.Equal(PlanenViewModel.OhneKarteText, seite.Planen.Status);
        Assert.Null(seite.Planen.StatusAktion);
        Assert.Equal(Standortzugang.AusText, seite.Abfahren.Status);
        Assert.NotEmpty(seite.Abkuerzungen);
        seite.Leave();
    }
}
