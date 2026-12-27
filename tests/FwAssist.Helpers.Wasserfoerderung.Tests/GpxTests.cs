using System.Globalization;
using System.Text;
using System.Xml.Linq;
using FwAssist.AppLogic.Services;
using static FwAssist.Testing.RoadFixtures;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

// GPX SPEICHERN (#314): what the file holds, and when and how the page offers and reports it.
public sealed class GpxTests : IDisposable
{
    private static readonly XNamespace Gpx = "http://www.topografix.com/GPX/1/1";

    private readonly Aufbau _aufbau = new();

    public void Dispose() => _aufbau.Dispose();

    private async Task<PlanenViewModel> Geplant(Func<double, double>? hoehe = null)
    {
        var planen = _aufbau.MitPaket(hoehe ?? (x => 500 + (0.01 * x)), [Way(1, 1, 2, (0, 0), (2500, 0))]).Oeffne().Planen;
        planen.ZeigeKarteCommand.Execute(null);
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(1000, 0));
        await planen.Berechnung;
        await planen.Strecke.Pruefung;
        planen.ZeigeAbschnitteCommand.Execute(null);
        _aufbau.PruefeSeite();
        return planen;
    }

    private async Task<XElement> Speichere(GpxAusgabe gpx)
    {
        await gpx.SpeichernCommand.ExecuteAsync(null);
        _aufbau.PruefeSeite();
        var (_, inhalt) = _aufbau.Ablageort.Saved[^1];
        return XDocument.Parse(Encoding.UTF8.GetString(inhalt)).Root ?? throw new InvalidOperationException("The file is empty.");
    }

    private static double Zahl(XAttribute? a) => double.Parse(a?.Value ?? string.Empty, CultureInfo.InvariantCulture);

    private static void AssertBei(FwAssist.Core.Map.GeoPoint erwartet, XElement punkt)
    {
        Assert.Equal(erwartet.Latitude, Zahl(punkt.Attribute("lat")), tolerance: 1e-7);
        Assert.Equal(erwartet.Longitude, Zahl(punkt.Attribute("lon")), tolerance: 1e-7);
    }

    [Fact]
    public async Task A_planned_route_is_one_track_with_a_waypoint_for_each_pump_and_both_ends()
    {
        var planen = await Geplant();

        var datei = await Speichere(planen.Gpx);

        Assert.Equal("schlauchstrecke-geplant.gpx", Assert.Single(_aufbau.Ablageort.Saved).Name);
        Assert.Equal(Gpx + "gpx", datei.Name);
        Assert.Equal(("1.1", "FwAssist"), (datei.Attribute("version")?.Value, datei.Attribute("creator")?.Value));
        Assert.Equal(["wpt", "wpt", "wpt", "trk"], datei.Elements().Select(e => e.Name.LocalName));
        Assert.Equal(["Wasserentnahme", "Verstärkerpumpe 2", "Wasserabgabe"], datei.Elements(Gpx + "wpt").Select(w => w.Element(Gpx + "name")?.Value));

        var strecke = Assert.IsType<Strecke>(planen.Strecke.Strecke);
        var spur = datei.Elements(Gpx + "trk").Single();
        Assert.Equal("Schlauchstrecke geplant", spur.Element(Gpx + "name")?.Value);
        var punkte = Assert.Single(spur.Elements(Gpx + "trkseg")).Elements(Gpx + "trkpt").ToList();
        Assert.Equal(strecke.Punkte.Count, punkte.Count);
        Assert.All(strecke.Punkte.Zip(punkte), p => AssertBei(p.First.Position, p.Second));
        AssertBei(strecke.Linie[0], datei.Elements(Gpx + "wpt").First());
        AssertBei(strecke.Linie[^1], datei.Elements(Gpx + "wpt").Last());
    }

    [Fact]
    public async Task A_moved_pump_is_in_the_file_where_it_was_moved_to_and_the_route_stays_as_it_is()
    {
        var planen = await Geplant();
        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        planen.Strecke.VersetzenBeendenCommand.Execute(null);
        var (strecke, plan) = (Assert.IsType<Strecke>(planen.Strecke.Strecke), planen.Strecke.Geplant());

        var pumpe = (await Speichere(planen.Gpx)).Elements(Gpx + "wpt").ElementAt(1);

        AssertBei(strecke.Bei(plan.Standorte[1]), pumpe);
        Assert.Same(strecke, planen.Strecke.Strecke);
        Assert.Same(plan, planen.Strecke.Plan);
    }

    [Fact]
    public async Task Heights_of_the_kartenpaket_are_written_for_the_way_and_the_pumps()
    {
        var planen = await Geplant(x => 500 + (0.05 * x));
        var bei = planen.Strecke.Geplant().Standorte[1];

        var datei = await Speichere(planen.Gpx);

        double Hoehe(XElement e) => double.Parse(e.Element(Gpx + "ele")?.Value ?? string.Empty, CultureInfo.InvariantCulture);
        Assert.All(datei.Descendants(Gpx + "trkpt"), p => Assert.InRange(Hoehe(p), 499, 551));
        var marken = datei.Elements(Gpx + "wpt").Select(Hoehe).ToList();
        Assert.InRange(marken[0], 499.5, 500.5);
        Assert.InRange(marken[1], 500 + (0.05 * bei) - 0.5, 500 + (0.05 * bei) + 0.5);
        Assert.InRange(marken[^1], 549.5, 550.5);
    }

    [Fact]
    public async Task Numbers_have_a_decimal_point_on_a_german_phone_and_the_file_no_time()
    {
        var vorher = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            var datei = await Speichere((await Geplant()).Gpx);

            Assert.All(datei.Descendants().Attributes().Where(a => a.Name.LocalName is "lat" or "lon"), a => Assert.Matches(@"^\d+\.\d{7}$", a.Value));
            Assert.All(datei.Descendants(Gpx + "ele"), e => Assert.Matches(@"^\d+\.\d$", e.Value));
            Assert.Empty(datei.Descendants(Gpx + "time"));
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_gap_splits_the_recorded_track_and_nothing_on_the_luftlinie_is_written(bool mitHoehen)
    {
        if (mitHoehen)
        {
            _aufbau.MitPaket(_ => 500);
        }

        var seite = _aufbau.OeffneUndStarte();
        _aufbau.Fahre(0, 100);
        _aufbau.Uhr.Advance(TimeSpan.FromMinutes(1));
        _aufbau.Fix(300);
        _aufbau.Fahre(300, 400);
        seite.Abfahren.BeendenCommand.Execute(null);

        var datei = await Speichere(seite.Abfahren.Gpx);

        Assert.Equal("schlauchstrecke-aufgezeichnet.gpx", _aufbau.Ablageort.Saved[0].Name);
        var spur = datei.Elements(Gpx + "trk").Single();
        Assert.Equal("Schlauchstrecke aufgezeichnet", spur.Element(Gpx + "name")?.Value);
        var teile = spur.Elements(Gpx + "trkseg").Select(s => s.Elements(Gpx + "trkpt").ToList()).ToList();
        Assert.Equal(2, teile.Count);
        AssertBei(At(0, 0), teile[0][0]);
        AssertBei(At(100, 0), teile[0][^1]);
        AssertBei(At(300, 0), teile[1][0]);
        AssertBei(At(400, 0), teile[1][^1]);
        Assert.Equal(mitHoehen, datei.Descendants(Gpx + "ele").Any());
    }

    [Fact]
    public async Task Heights_of_the_barometer_are_not_written()
    {
        _aufbau.Barometer.Exists = true;
        var seite = _aufbau.Oeffne();
        seite.IsAbfahren = true;
        seite.Abfahren.StartenCommand.Execute(null);
        _aufbau.Barometer.Settle(1000);
        _aufbau.Fix(0);
        _aufbau.Fahre(0, 200);
        seite.Abfahren.BeendenCommand.Execute(null);
        Assert.All(Assert.IsType<Strecke>(seite.Abfahren.Strecke.Strecke).Punkte, p => Assert.NotNull(p.Hoehe));

        var datei = await Speichere(seite.Abfahren.Gpx);

        Assert.NotEmpty(datei.Descendants(Gpx + "trkpt"));
        Assert.Empty(datei.Descendants(Gpx + "ele"));
    }

    [Fact]
    public void It_is_offered_for_a_finished_recording_only()
    {
        var fahrt = _aufbau.MitPaket(_ => 500).Oeffne().Abfahren;
        Assert.False(fahrt.Gpx.IsAngeboten);
        fahrt.StartenCommand.Execute(null);
        _aufbau.Fix(0);
        _aufbau.Fahre(0, 200);
        Assert.False(fahrt.Gpx.IsAngeboten);
        Assert.False(fahrt.Gpx.SpeichernCommand.CanExecute(null));

        fahrt.BeendenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.True(fahrt.Gpx.IsAngeboten);

        fahrt.WirklichLoeschenCommand.Execute(null);
        _aufbau.PruefeSeite();
        Assert.False(fahrt.Gpx.IsAngeboten);
    }

    [Fact]
    public async Task A_device_that_cannot_save_offers_nothing()
    {
        using var aufbau = new Aufbau { OhneAblageort = true };
        var planen = aufbau.MitPaket(_ => 500, [Way(1, 1, 2, (0, 0), (2500, 0))]).Oeffne().Planen;
        planen.Karte.TippeCommand.Execute(At(0, 0));
        planen.Karte.TippeCommand.Execute(At(1000, 0));
        await planen.Berechnung;

        Assert.True(planen.Strecke.HasPlan);
        Assert.False(planen.Gpx.IsAngeboten);
    }

    [Fact]
    public async Task Success_is_shown_and_announced_until_the_route_changes()
    {
        var planen = await Geplant();

        await Speichere(planen.Gpx);

        Assert.Equal(GpxAusgabe.GespeichertText, planen.Gpx.Meldung);
        Assert.Null(planen.Gpx.Fehler);
        Assert.Contains(GpxAusgabe.GespeichertText, _aufbau.Vorleser.Said);

        planen.Strecke.VersetzenStartenCommand.Execute(null);
        planen.Strecke.ZurueckVersetzenCommand.Execute(null);
        Assert.Null(planen.Gpx.Meldung);
    }

    [Fact]
    public async Task Failure_is_shown_and_announced_every_time_and_gone_on_coming_back_to_the_page()
    {
        var planen = await Geplant();
        _aufbau.Ablageort.Failure = new FileSaveException("Datei nicht gespeichert.");

        await planen.Gpx.SpeichernCommand.ExecuteAsync(null);
        await planen.Gpx.SpeichernCommand.ExecuteAsync(null);
        _aufbau.PruefeSeite();

        Assert.Equal("Datei nicht gespeichert.", planen.Gpx.Fehler);
        Assert.Null(planen.Gpx.Meldung);
        Assert.Equal(2, _aufbau.Vorleser.Said.Count(s => s == "Datei nicht gespeichert."));

        planen.ZeigeKarteCommand.Execute(null);
        planen.ZeigeAbschnitteCommand.Execute(null);
        Assert.Null(planen.Gpx.Fehler);
    }

    [Fact]
    public async Task Backing_out_of_the_dialog_says_nothing()
    {
        var planen = await Geplant();
        _aufbau.Ablageort.BacksOut = true;

        await planen.Gpx.SpeichernCommand.ExecuteAsync(null);

        Assert.Null(planen.Gpx.Meldung);
        Assert.Null(planen.Gpx.Fehler);
        Assert.True(planen.Gpx.SpeichernCommand.CanExecute(null));
    }

    [Fact]
    public async Task While_the_dialog_is_open_the_button_does_not_open_a_second_one()
    {
        var planen = await Geplant();
        var offen = new TaskCompletionSource<bool>();
        _aufbau.Ablageort.Open = offen;

        var lauf = planen.Gpx.SpeichernCommand.ExecuteAsync(null);
        Assert.False(planen.Gpx.SpeichernCommand.CanExecute(null));
        offen.SetResult(true);
        await lauf;

        Assert.Single(_aufbau.Ablageort.Saved);
        Assert.True(planen.Gpx.SpeichernCommand.CanExecute(null));
    }

    [Fact]
    public void A_height_lies_on_the_slope_between_its_points_and_is_unknown_beside_one_without()
    {
        var strecke = new Strecke([new(At(0, 0), 500), new(At(100, 0), 510), new(At(200, 0), null)]);

        Assert.Equal(500, strecke.HoeheBei(0) ?? double.NaN, precision: 3);
        Assert.Equal(505, strecke.HoeheBei(50) ?? double.NaN, precision: 1);
        Assert.Null(strecke.HoeheBei(150));
        Assert.Null(strecke.HoeheBei(1000));
    }
}
