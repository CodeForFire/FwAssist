using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using FwAssist.Core.Map;
using FwAssist.Testing;

namespace FwAssist.Helpers.Hydranten.Tests;

public class RichtungspfeilViewModelTests
{
    private static readonly GeoPoint Phone = new(48.1785, 11.2555);

    // About 111 m due north of the phone.
    private static readonly WaterPoint Hydrant = new(new GeoPoint(48.1795, 11.2555), WaterPointKind.Hydrant, string.Empty);

    private readonly FakeLocationSource _location = new();
    private readonly FakeCompass _compass = new();
    private readonly FakeTimeProvider _time = new();

    private readonly FakeAttentionSignal _signal = new();

    private readonly FakeScreenReader _reader = new();

    private readonly FakeSystemSettings _system = new();

    private RichtungspfeilViewModel Pfeil(ICompass? compass = null) =>
        new(Hydrant, _location, compass ?? _compass, _time, _signal, _reader, _system);

    private async Task<RichtungspfeilViewModel> Running()
    {
        var pfeil = Pfeil();
        await pfeil.StartAsync();
        return pfeil;
    }

    [Fact]
    public async Task Started_it_runs_the_gps_and_the_compass_and_searches_until_the_first_fix()
    {
        var pfeil = await Running();

        Assert.True(_location.IsRunning);
        Assert.True(_compass.IsRunning);
        Assert.Equal(RichtungspfeilViewModel.SuchtText, pfeil.Status);
        Assert.False(pfeil.ShowsArrow);
        Assert.Null(pfeil.DistanceText);
    }

    [Fact]
    public async Task With_a_fix_and_a_heading_the_arrow_points_to_the_hydrant_relative_to_the_phone()
    {
        var pfeil = await Running();

        _location.Move(Phone, _time.GetUtcNow(), accuracy: 7.2);
        _compass.Turn(90);

        Assert.True(pfeil.ShowsArrow);
        Assert.Null(pfeil.Status);
        Assert.Equal(270, pfeil.ArrowAngle, precision: 0);
        Assert.Equal("111 m", pfeil.DistanceText);
        Assert.Equal("Richtung N (0°)", pfeil.DirectionText);
        Assert.Equal("GPS ± 8 m", pfeil.AccuracyText);
    }

    [Fact]
    public async Task The_arrow_follows_the_phone_as_it_moves_and_turns()
    {
        var pfeil = await Running();
        _location.Move(Phone, _time.GetUtcNow());
        _compass.Turn(0);
        Assert.Equal(0, pfeil.ArrowAngle, precision: 0);

        _location.Move(new GeoPoint(48.1795, 11.2545), _time.GetUtcNow());
        _compass.Turn(45);

        Assert.Equal(45, pfeil.ArrowAngle, precision: 0);
        Assert.Equal("74 m", pfeil.DistanceText);
        Assert.Equal("Richtung O (90°)", pfeil.DirectionText);
    }

    [Fact]
    public async Task The_arrow_needs_both_a_fix_and_a_heading()
    {
        var pfeil = await Running();

        _compass.Turn(90);
        Assert.False(pfeil.ShowsArrow);

        var other = await Running();
        _location.Move(Phone, _time.GetUtcNow());
        Assert.Null(other.Heading);
        Assert.False(other.ShowsArrow);
    }

    [Fact]
    public async Task Within_ten_metres_the_hydrant_is_reached_signalled_once_and_the_arrow_stays_for_the_last_metres()
    {
        var pfeil = await Running();
        _compass.Turn(0);
        _location.Move(Phone, _time.GetUtcNow());
        Assert.False(pfeil.IsArrived);
        Assert.Equal(0, _signal.Played);

        _location.Move(Toward(8), _time.GetUtcNow());

        Assert.True(pfeil.IsArrived);
        Assert.Equal(1, _signal.Played);
        Assert.True(pfeil.ShowsArrow);
        Assert.Null(pfeil.Status);
    }

    // A fix wanders by metres while the phone stands still; at the 10 m line that must not beep over and over (#70).
    [Fact]
    public async Task A_fix_wandering_around_ten_metres_signals_the_arrival_only_once()
    {
        var pfeil = await Running();

        foreach (var metres in new[] { 9.0, 12, 8, 15, 19, 9 })
        {
            _location.Move(Toward(metres), _time.GetUtcNow());
            Assert.True(pfeil.IsArrived);
        }

        Assert.Equal(1, _signal.Played);
    }

    [Fact]
    public async Task Leaving_past_twenty_metres_and_coming_back_signals_the_arrival_again()
    {
        var pfeil = await Running();
        _location.Move(Toward(5), _time.GetUtcNow());

        _location.Move(Toward(25), _time.GetUtcNow());
        Assert.False(pfeil.IsArrived);

        _location.Move(Toward(6), _time.GetUtcNow());
        Assert.True(pfeil.IsArrived);
        Assert.Equal(2, _signal.Played);
    }

    [Fact]
    public async Task Without_a_signal_the_arrival_is_still_shown()
    {
        var pfeil = new RichtungspfeilViewModel(Hydrant, _location, _compass, _time);
        await pfeil.StartAsync();

        _location.Move(Toward(5), _time.GetUtcNow());

        Assert.True(pfeil.IsArrived);
    }

    [Fact]
    public async Task A_fix_older_than_15_seconds_is_reported_lost_at_the_next_compass_reading()
    {
        var pfeil = await Running();
        _location.Move(Phone, _time.GetUtcNow());
        _compass.Turn(0);

        _time.Advance(TimeSpan.FromSeconds(15));
        _compass.Turn(0);
        Assert.False(pfeil.IsLost);

        _time.Advance(TimeSpan.FromSeconds(1));
        var changed = new List<string?>();
        pfeil.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _compass.Turn(0);

        Assert.True(pfeil.IsLost);
        Assert.False(pfeil.ShowsArrow);
        Assert.Equal(RichtungspfeilViewModel.VerlorenText, pfeil.Status);
        Assert.Contains(nameof(RichtungspfeilViewModel.IsLost), changed);
        Assert.Contains(nameof(RichtungspfeilViewModel.Status), changed);
        Assert.Contains(nameof(RichtungspfeilViewModel.ShowsArrow), changed);
    }

    [Fact]
    public async Task A_refused_permission_says_how_to_grant_it_and_starts_nothing()
    {
        _location.Access = LocationAccess.Denied;

        var pfeil = await Running();

        Assert.Equal(RichtungspfeilViewModel.VerweigertText, pfeil.Status);
        Assert.False(pfeil.IsRunning);
        Assert.False(_compass.IsRunning);
        _location.Move(Phone, _time.GetUtcNow());
        Assert.Null(pfeil.Fix);
    }

    [Fact]
    public async Task Location_switched_off_says_to_switch_it_on()
    {
        _location.Access = LocationAccess.SwitchedOff;

        var pfeil = await Running();

        Assert.Equal(RichtungspfeilViewModel.AusgeschaltetText, pfeil.Status);
        Assert.False(_compass.IsRunning);
    }

    [Fact]
    public async Task Without_a_compass_it_names_the_himmelsrichtung_instead()
    {
        _compass.Present = false;
        var pfeil = await Running();

        _location.Move(Phone, _time.GetUtcNow());
        _compass.Turn(90);

        Assert.False(pfeil.HasCompass);
        Assert.Null(pfeil.Heading);
        Assert.False(pfeil.ShowsArrow);
        Assert.Equal("Richtung N (0°)", pfeil.DirectionText);
        Assert.Equal(RichtungspfeilViewModel.OhneKompassText, pfeil.Status);
    }

    [Fact]
    public async Task A_platform_without_a_compass_service_is_the_same()
    {
        var pfeil = new RichtungspfeilViewModel(Hydrant, _location, null, _time);

        await pfeil.StartAsync();
        _location.Move(Phone, _time.GetUtcNow());

        Assert.False(pfeil.HasCompass);
        Assert.Equal(RichtungspfeilViewModel.OhneKompassText, pfeil.Status);
    }

    [Fact]
    public async Task Stopping_stops_the_gps_and_the_compass_and_ignores_what_still_arrives()
    {
        var pfeil = await Running();

        pfeil.Stop();
        pfeil.Stop();
        _location.Move(Phone, _time.GetUtcNow());
        _compass.Turn(90);

        Assert.False(_location.IsRunning);
        Assert.False(_compass.IsRunning);
        Assert.Equal(1, _location.Stops);
        Assert.Null(pfeil.Fix);
        Assert.Null(pfeil.Heading);
        Assert.Null(pfeil.Status);
    }

    [Fact]
    public async Task Stopped_while_the_permission_dialog_is_open_the_gps_does_not_run_on()
    {
        _location.PermissionGate = new TaskCompletionSource();
        var pfeil = Pfeil();
        var starting = pfeil.StartAsync();

        pfeil.Stop();
        _location.PermissionGate.SetResult();
        await starting;

        Assert.False(_location.IsRunning);
        Assert.False(_compass.IsRunning);
        Assert.False(pfeil.IsRunning);
        _location.Move(Phone, _time.GetUtcNow());
        Assert.Null(pfeil.Fix);
    }

    [Fact]
    public async Task Starting_twice_asks_once()
    {
        var pfeil = await Running();

        await pfeil.StartAsync();

        Assert.Equal(1, _location.Starts);
    }

    // A point this many metres due south of the hydrant: a degree of latitude is about 111.195 m.
    private static GeoPoint Toward(double metres) =>
        new(Hydrant.Position.Latitude - (metres / 111_195.0), Hydrant.Position.Longitude);

    // TalkBack is told through IScreenReader: Avalonia passes no live region on for a text (#129).
    [Fact]
    public async Task The_arrival_is_said_at_once_and_the_distance_on_the_way_is_not()
    {
        var pfeil = await Running();
        _compass.Turn(0);
        _location.Move(Phone, _time.GetUtcNow());
        _reader.Said.Clear();
        _reader.SaidAtOnce.Clear();

        _location.Move(Toward(40), _time.GetUtcNow());
        _location.Move(Toward(8), _time.GetUtcNow());
        _location.Move(Toward(6), _time.GetUtcNow());

        Assert.True(pfeil.IsArrived);
        Assert.Equal([RichtungspfeilViewModel.AngekommenText], _reader.Said);
        Assert.Equal(_reader.Said, _reader.SaidAtOnce);
    }

    [Fact]
    public async Task The_arrows_status_is_said_when_it_changes()
    {
        var pfeil = Pfeil();
        Assert.Empty(_reader.Said);

        await pfeil.StartAsync();

        Assert.Equal([RichtungspfeilViewModel.SuchtText], _reader.Said);
        Assert.Empty(_reader.SaidAtOnce);
    }

    // Android: say what the position is for before asking a second time (#129).
    [Fact]
    public async Task Refused_once_the_arrow_says_what_the_position_is_for_before_it_asks_again()
    {
        _location.NeedsExplanation = true;
        var pfeil = Pfeil();

        await pfeil.StartAsync();

        Assert.Equal(0, _location.Starts);
        Assert.False(pfeil.IsRunning);
        Assert.True(pfeil.IsExplaining);
        Assert.Equal(RichtungspfeilViewModel.ErklaerungText, pfeil.Status);
        Assert.Equal(RichtungspfeilViewModel.FreigebenLabel, pfeil.ActionLabel);
        Assert.Contains(RichtungspfeilViewModel.ErklaerungText, _reader.Said);

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(1, _location.Starts);
        Assert.True(pfeil.IsRunning);
        Assert.False(pfeil.IsExplaining);
        Assert.Equal(RichtungspfeilViewModel.SuchtText, pfeil.Status);
        Assert.Null(pfeil.ActionLabel);
    }

    [Fact]
    public async Task Refused_in_the_dialog_while_android_would_still_ask_the_arrow_explains_and_offers_the_dialog_again()
    {
        _location.Access = LocationAccess.Denied;
        _location.NeedsExplanationAfterDenial = true;
        var pfeil = Pfeil();

        await pfeil.StartAsync();

        Assert.Equal(1, _location.Starts);
        Assert.False(pfeil.IsRunning);
        Assert.Equal(RichtungspfeilViewModel.ErklaerungText, pfeil.Status);
        Assert.Equal(RichtungspfeilViewModel.FreigebenLabel, pfeil.ActionLabel);

        _location.Access = LocationAccess.Granted;
        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(2, _location.Starts);
        Assert.True(pfeil.IsRunning);
        Assert.Null(pfeil.ActionLabel);
    }

    [Fact]
    public async Task Refused_for_good_the_arrow_opens_android_s_settings_and_then_offers_to_try_again()
    {
        _location.Access = LocationAccess.Denied;
        var pfeil = Pfeil();
        await pfeil.StartAsync();

        Assert.Equal(RichtungspfeilViewModel.VerweigertText, pfeil.Status);
        Assert.False(pfeil.IsExplaining);
        Assert.Equal(RichtungspfeilViewModel.AppEinstellungenLabel, pfeil.ActionLabel);

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(1, _system.AppSettings);
        Assert.Equal(0, _system.LocationSettings);
        Assert.Equal(1, _location.Starts);
        Assert.True(pfeil.SettingsOpened);
        Assert.Equal(RichtungspfeilViewModel.ErneutLabel, pfeil.ActionLabel);
        Assert.Null(pfeil.Hinweis);

        _location.Access = LocationAccess.Granted;
        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(2, _location.Starts);
        Assert.True(pfeil.IsRunning);
        Assert.False(pfeil.SettingsOpened);
        Assert.Null(pfeil.ActionLabel);
        Assert.Equal(RichtungspfeilViewModel.SuchtText, pfeil.Status);
    }

    [Fact]
    public async Task Still_refused_after_the_settings_the_arrow_offers_the_settings_again()
    {
        _location.Access = LocationAccess.Denied;
        var pfeil = Pfeil();
        await pfeil.StartAsync();
        await pfeil.ActionCommand.ExecuteAsync(null);

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(2, _location.Starts);
        Assert.Equal(RichtungspfeilViewModel.AppEinstellungenLabel, pfeil.ActionLabel);
    }

    [Fact]
    public async Task With_location_switched_off_the_arrow_opens_android_s_location_settings()
    {
        _location.Access = LocationAccess.SwitchedOff;
        var pfeil = Pfeil();
        await pfeil.StartAsync();

        Assert.Equal(RichtungspfeilViewModel.StandortEinschaltenLabel, pfeil.ActionLabel);

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(0, _system.AppSettings);
        Assert.Equal(1, _system.LocationSettings);
        Assert.Equal(RichtungspfeilViewModel.ErneutLabel, pfeil.ActionLabel);
    }

    [Theory]
    [InlineData(LocationAccess.Denied)]
    [InlineData(LocationAccess.SwitchedOff)]
    public async Task Without_a_way_to_android_s_settings_the_arrow_can_only_be_tried_again(LocationAccess access)
    {
        _location.Access = access;
        var pfeil = new RichtungspfeilViewModel(Hydrant, _location, _compass, _time);
        await pfeil.StartAsync();

        Assert.Equal(RichtungspfeilViewModel.ErneutLabel, pfeil.ActionLabel);

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(2, _location.Starts);
    }

    [Theory]
    [InlineData(LocationAccess.Denied, RichtungspfeilViewModel.AppEinstellungenLabel)]
    [InlineData(LocationAccess.SwitchedOff, RichtungspfeilViewModel.StandortEinschaltenLabel)]
    public async Task Settings_that_do_not_open_say_so_and_stay_on_offer(LocationAccess access, string label)
    {
        _system.Opens = false;
        _location.Access = access;
        var pfeil = Pfeil();
        await pfeil.StartAsync();

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.True(pfeil.SettingsFailed);
        Assert.False(pfeil.SettingsOpened);
        Assert.Equal(RichtungspfeilViewModel.EinstellungenFehlerText, pfeil.Hinweis);
        Assert.Equal(label, pfeil.ActionLabel);
        Assert.Contains(RichtungspfeilViewModel.EinstellungenFehlerText, _reader.Said);

        _system.Opens = true;
        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.False(pfeil.SettingsFailed);
        Assert.Null(pfeil.Hinweis);
        Assert.Equal(RichtungspfeilViewModel.ErneutLabel, pfeil.ActionLabel);
    }

    // The arrow pointed as confidently as ever with a fix of ± 1.800 m (#129).
    [Fact]
    public async Task With_only_the_approximate_position_the_arrow_warns_and_leads_to_the_permission()
    {
        _location.IsApproximate = true;
        var pfeil = await Running();

        Assert.True(pfeil.IsApproximate);
        Assert.Equal(RichtungspfeilViewModel.UngefaehrText, pfeil.Hinweis);
        Assert.Equal(RichtungspfeilViewModel.GenauLabel, pfeil.ActionLabel);
        Assert.Contains(RichtungspfeilViewModel.UngefaehrText, _reader.Said);

        await pfeil.ActionCommand.ExecuteAsync(null);

        Assert.Equal(1, _system.AppSettings);
        Assert.False(pfeil.SettingsOpened);
        Assert.Equal(RichtungspfeilViewModel.GenauLabel, pfeil.ActionLabel);
        Assert.Equal(1, _location.Starts);
    }

    [Fact]
    public async Task The_exact_position_allowed_in_the_settings_takes_the_warning_away_with_the_next_fix()
    {
        _location.IsApproximate = true;
        var pfeil = await Running();

        _location.IsApproximate = false;
        _location.Move(Phone, _time.GetUtcNow());

        Assert.False(pfeil.IsApproximate);
        Assert.Null(pfeil.Hinweis);
        Assert.Null(pfeil.ActionLabel);

        _location.IsApproximate = true;
        _location.Move(Phone, _time.GetUtcNow());

        Assert.Equal(RichtungspfeilViewModel.UngefaehrText, pfeil.Hinweis);
    }

    [Fact]
    public async Task The_approximate_warning_needs_no_way_to_the_settings_and_a_refused_arrow_does_not_show_it()
    {
        _location.IsApproximate = true;
        var pfeil = new RichtungspfeilViewModel(Hydrant, _location, _compass, _time);
        await pfeil.StartAsync();

        Assert.Equal(RichtungspfeilViewModel.UngefaehrText, pfeil.Hinweis);
        Assert.Null(pfeil.ActionLabel);

        var refused = Pfeil();
        _location.Access = LocationAccess.Denied;
        await refused.StartAsync();

        Assert.Null(refused.Hinweis);
    }

    [Fact]
    public async Task An_exact_position_has_nothing_to_add_and_nothing_to_do()
    {
        var pfeil = await Running();

        Assert.False(pfeil.IsApproximate);
        Assert.Null(pfeil.Hinweis);
        Assert.Null(pfeil.ActionLabel);
        await pfeil.ActionCommand.ExecuteAsync(null);
        Assert.Equal(0, _system.AppSettings);
        Assert.Equal(1, _location.Starts);
    }

    // How far off the compass may be stands beside the GPS, rounded up to 5° (#262).
    [Theory]
    [InlineData(0.4, "GPS ± 8 m · Kompass ± 5°")]
    [InlineData(5.0, "GPS ± 8 m · Kompass ± 5°")]
    [InlineData(11.0, "GPS ± 8 m · Kompass ± 15°")]
    [InlineData(null, "GPS ± 8 m")]
    public async Task The_compass_accuracy_stands_beside_the_gps_accuracy_where_the_phone_gives_one(double? accuracy, string expected)
    {
        var pfeil = await Running();
        _location.Move(Phone, _time.GetUtcNow(), accuracy: 7.2);

        _compass.Turn(90, accuracy);

        Assert.Equal(expected, pfeil.AccuracyText);
        Assert.Null(pfeil.KompassHinweis);
    }

    [Fact]
    public async Task A_compass_estimate_worse_than_30_degrees_warns_until_it_is_back_at_25()
    {
        var pfeil = await Running();
        _location.Move(Phone, _time.GetUtcNow());

        _compass.Turn(90, 30);
        Assert.Null(pfeil.KompassHinweis);

        _compass.Turn(90, 31);
        Assert.Equal("Kompass ungenau: Handy in Achterform bewegen.", pfeil.KompassHinweis);
        Assert.True(pfeil.ShowsArrow);

        _compass.Turn(90, 26);
        Assert.NotNull(pfeil.KompassHinweis);

        _compass.Turn(90, 25);
        Assert.Null(pfeil.KompassHinweis);
    }

    // The Galaxy A54 gives no estimate, so the warning has to work without one (#262).
    [Fact]
    public async Task A_poor_calibration_warns_without_an_estimate_and_a_good_one_does_not()
    {
        var pfeil = await Running();

        _compass.Turn(90, calibration: CompassCalibration.Good);
        Assert.Null(pfeil.KompassHinweis);

        _compass.Turn(90, calibration: CompassCalibration.Poor);
        Assert.Equal(RichtungspfeilViewModel.KompassUngenauText, pfeil.KompassHinweis);
    }

    // Only an estimate that was itself too poor has to come back to 25°.
    [Fact]
    public async Task A_calibration_warning_ends_with_the_calibration_whatever_the_estimate_up_to_30_degrees()
    {
        var pfeil = await Running();

        _compass.Turn(90, 26, CompassCalibration.Poor);
        Assert.NotNull(pfeil.KompassHinweis);

        _compass.Turn(90, 26, CompassCalibration.Good);
        Assert.Null(pfeil.KompassHinweis);
    }

    [Fact]
    public async Task The_compass_warning_and_its_end_are_each_said_once_and_the_degrees_never()
    {
        await Running();
        _compass.Turn(90, 10);
        _reader.Said.Clear();
        _reader.SaidAtOnce.Clear();

        _compass.Turn(90, 40);
        _compass.Turn(95, 50);
        _compass.Turn(90, 45);
        Assert.Equal([RichtungspfeilViewModel.KompassUngenauText], _reader.Said);

        _compass.Turn(90, 10);
        _compass.Turn(90, 15);
        Assert.Equal([RichtungspfeilViewModel.KompassUngenauText, RichtungspfeilViewModel.KompassGenauText], _reader.Said);

        // At once: a text that waits is replaced by the next one, such as the GPS signal being lost.
        Assert.Equal(_reader.Said, _reader.SaidAtOnce);
    }

    // Nothing says the compass is right again when the phone merely stops giving an estimate.
    [Fact]
    public async Task A_poor_estimate_that_goes_missing_warns_on_until_the_calibration_is_good()
    {
        var pfeil = await Running();
        _compass.Turn(90, 40);

        _compass.Turn(90);
        Assert.NotNull(pfeil.KompassHinweis);
        Assert.DoesNotContain(RichtungspfeilViewModel.KompassGenauText, _reader.Said);

        _compass.Turn(90, calibration: CompassCalibration.Good);
        Assert.Null(pfeil.KompassHinweis);
    }

    [Fact]
    public async Task The_compass_warning_does_not_hide_the_one_about_the_position()
    {
        _location.IsApproximate = true;
        var pfeil = await Running();

        _compass.Turn(90, calibration: CompassCalibration.Poor);

        Assert.Equal(RichtungspfeilViewModel.UngefaehrText, pfeil.Hinweis);
        Assert.Equal(RichtungspfeilViewModel.KompassUngenauText, pfeil.KompassHinweis);
    }
}
