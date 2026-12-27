using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Stoppuhr.Tests;

public class StoppuhrViewModelTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly ManualTicker _ticker = new();
    private readonly InMemoryHelperSettings _settings = new();
    private readonly FakeAttentionSignal _signal = new();
    private readonly FakeScreenReader _reader = new();

    private StoppuhrViewModel Vm() => new(_time, _ticker);

    [Fact]
    public void Starts_at_zero_with_the_start_button()
    {
        var vm = Vm();

        Assert.Equal("00:00", vm.Display);
        Assert.Equal("START", vm.StartStopLabel);
        Assert.False(vm.IsRunning);
    }

    [Fact]
    public void A_running_stopwatch_follows_the_clock_on_every_tick()
    {
        var vm = Vm();
        vm.StartStopCommand.Execute(null);

        _time.Advance(TimeSpan.FromSeconds(65));
        _ticker.Tick();

        Assert.Equal("01:05", vm.Display);
        Assert.Equal("STOPP", vm.StartStopLabel);
    }

    [Fact]
    public void Changing_the_phones_time_does_not_change_the_measured_time()
    {
        var vm = Vm();
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromMinutes(1));

        _time.SetWallClock(_time.GetUtcNow() - TimeSpan.FromMinutes(5));
        _ticker.Tick();
        Assert.Equal("01:00", vm.Display);

        _time.SetWallClock(_time.GetUtcNow() + TimeSpan.FromHours(2));
        vm.StartStopCommand.Execute(null);
        Assert.Equal("01:00", vm.Display);
    }

    [Fact]
    public void It_ticks_only_while_running()
    {
        var vm = Vm();
        Assert.Equal(0, _ticker.SubscriberCount);

        vm.StartStopCommand.Execute(null);
        Assert.Equal(1, _ticker.SubscriberCount);

        vm.StartStopCommand.Execute(null);
        Assert.Equal(0, _ticker.SubscriberCount);
    }

    [Fact]
    public void Stopping_freezes_the_display_at_the_moment_of_the_press()
    {
        var vm = Vm();
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(12.7));

        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromMinutes(5));
        _ticker.Tick();

        Assert.Equal("00:12", vm.Display);
    }

    [Fact]
    public void Zuruecksetzen_is_only_possible_while_stopped_and_returns_to_zero()
    {
        var vm = Vm();
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.False(vm.ResetCommand.CanExecute(null));

        vm.StartStopCommand.Execute(null);
        Assert.True(vm.ResetCommand.CanExecute(null));
        vm.ResetCommand.Execute(null);

        Assert.Equal("00:00", vm.Display);
    }

    [Fact]
    public void The_module_builds_its_view_model_from_the_shell_services()
    {
        var module = new StoppuhrModule();

        var vm = module.CreateViewModel(new HelperServices(_time, _ticker));

        Assert.IsType<StoppuhrViewModel>(vm);
        Assert.Equal(StoppuhrModule.HelperId, module.Id);
    }

    [Fact]
    public void The_module_hands_on_the_settings_and_the_signal()
    {
        _settings.Set("stoppuhr.vorgabe", "lp-brand-1");
        var vm = Assert.IsType<StoppuhrViewModel>(new StoppuhrModule().CreateViewModel(new HelperServices(_time, _ticker, _settings, Signal: _signal)));

        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(60));
        _ticker.Tick();

        Assert.Equal(1, _signal.Played);
    }

    [Fact]
    public void Without_a_stored_choice_it_opens_without_marks_and_never_rings()
    {
        var vm = Marked();

        Assert.Equal("ohne", vm.Vorgaben.Single(o => o.IsSelected).Id);
        Assert.Equal("Ohne Zeitmarken", vm.VorgabeTitle);
        Assert.False(vm.HasVorgabeTimes);
        Assert.False(vm.IsLeistungspruefung);
        Assert.False(vm.IsEigene);
        RunFor(TimeSpan.FromHours(2));

        Assert.Equal(0, _signal.Played);
        Assert.False(vm.HasMarke);
        Assert.False(vm.IsUeberschritten);
    }

    [Fact]
    public void The_selector_offers_the_leistungspruefungen_then_eigene_and_ohne()
    {
        var vm = Marked();

        Assert.Equal(["BRAND I", "BRAND II", "BRAND III", "THL A", "THL B", "EIGENE", "OHNE"], vm.Vorgaben.Select(o => o.Label));
        Assert.Equal("LP THL, Aufbau A: Fahrzeuge nach früherer Norm, z. B. LF 16 mit RW", vm.Vorgaben[3].Name);
    }

    [Fact]
    public void A_leistungspruefung_shows_its_times_its_start_and_its_source()
    {
        var vm = Marked();

        Choose(vm, "lp-brand-1");

        Assert.Equal("LP Brand, Variante I: Außenangriff, Wasser aus Hydranten", vm.VorgabeTitle);
        Assert.True(vm.HasVorgabeTimes);
        Assert.Equal("Höchstzeit 03:10 · Zeitmarken 60 s, 120 s, 180 s", vm.VorgabeTimes);
        Assert.True(vm.IsLeistungspruefung);
        Assert.Equal(Leistungspruefung.Vorgaben[0].Start, vm.VorgabeStart);
        Assert.Equal(Leistungspruefung.Vorgaben[0].Source, vm.VorgabeSource);
        Assert.Equal(Leistungspruefung.Abweichungen, StoppuhrViewModel.Abweichungen);
    }

    [Fact]
    public void Each_zeitansage_rings_exactly_once_and_says_which_it_was()
    {
        var vm = Marked();
        Choose(vm, "lp-brand-1");
        vm.StartStopCommand.Execute(null);

        for (var second = 1; second <= 185; second++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            _ticker.Tick();
            if (second == 59)
            {
                Assert.Equal(0, _signal.Played);
                Assert.False(vm.HasMarke);
            }

            if (second == 60)
            {
                Assert.Equal(1, _signal.Played);
                Assert.True(vm.HasMarke);
                Assert.Equal("60 s – Zeitansage", vm.Marke);
            }
        }

        Assert.Equal(3, _signal.Played);
        Assert.Equal("180 s – Zeitansage", vm.Marke);
        Assert.False(vm.IsUeberschritten);
    }

    [Fact]
    public void Past_the_hoechstzeit_the_time_is_exceeded_and_it_rings_once_more()
    {
        var vm = Marked();
        Choose(vm, "lp-brand-1");
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(190));
        Assert.False(vm.IsUeberschritten);
        var played = _signal.Played;

        RunFor(TimeSpan.FromSeconds(1));
        RunFor(TimeSpan.FromSeconds(30));

        Assert.True(vm.IsUeberschritten);
        Assert.Equal(played + 1, _signal.Played);
        Assert.Equal("ZEIT ÜBERSCHRITTEN", StoppuhrViewModel.UeberschrittenText);
    }

    [Fact]
    public void Marks_passed_while_the_phone_slept_ring_once_when_it_wakes()
    {
        var vm = Marked();
        Choose(vm, "lp-thl-a");
        vm.StartStopCommand.Execute(null);

        _time.Advance(TimeSpan.FromSeconds(250));
        _ticker.Tick();

        Assert.Equal(1, _signal.Played);
        Assert.Equal("240 s – Zeitansage", vm.Marke);
    }

    [Fact]
    public void A_stopped_stopwatch_shows_the_mark_when_stopped_and_rings_no_more()
    {
        var vm = Marked();
        Choose(vm, "lp-thl-b");
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(70));
        vm.StartStopCommand.Execute(null);

        Assert.Equal("60 s – Zeitansage", vm.Marke);
        _time.Advance(TimeSpan.FromMinutes(10));
        _ticker.Tick();
        Assert.Equal(1, _signal.Played);
        Assert.False(vm.IsUeberschritten);
    }

    [Fact]
    public void Zuruecksetzen_clears_the_mark_and_the_exceeded_time_and_the_marks_ring_again()
    {
        var vm = Marked();
        Choose(vm, "lp-brand-1");
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(200));
        vm.StartStopCommand.Execute(null);
        Assert.True(vm.IsUeberschritten);

        vm.ResetCommand.Execute(null);

        Assert.False(vm.IsUeberschritten);
        Assert.False(vm.HasMarke);
        Assert.Equal("00:00", vm.Display);
        var played = _signal.Played;
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(60));
        Assert.Equal(played + 1, _signal.Played);
    }

    [Fact]
    public void A_vorgabe_chosen_after_zuruecksetzen_rings_for_nothing_behind_the_time_brought_back()
    {
        var vm = Marked();
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(200));
        vm.StartStopCommand.Execute(null);
        vm.ResetCommand.Execute(null);
        Choose(vm, "lp-brand-1");

        vm.UndoResetCommand.Execute(null);

        Assert.Equal(0, _signal.Played);
        Assert.Equal("180 s – Zeitansage", vm.Marke);
        Assert.True(vm.IsUeberschritten);
    }

    // A mis-tap with gloves while it ran changed what rings and when (#179).
    [Fact]
    public void Choosing_another_vorgabe_while_running_keeps_the_one_it_started_with_and_its_marks()
    {
        var vm = Marked();
        Choose(vm, "lp-brand-1");
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(30));

        Choose(vm, "lp-thl-b");
        Choose(vm, "ohne");

        Assert.Equal("lp-brand-1", Assert.Single(vm.Vorgaben, o => o.IsSelected).Id);
        Assert.Equal(Leistungspruefung.Vorgaben[0].Title, vm.VorgabeTitle);
        Assert.Equal("Höchstzeit 03:10 · Zeitmarken 60 s, 120 s, 180 s", vm.VorgabeTimes);
        Assert.Equal("lp-brand-1", _settings.Get("stoppuhr.vorgabe"));
        RunFor(TimeSpan.FromSeconds(30));
        Assert.Equal(1, _signal.Played);
        Assert.Equal("60 s – Zeitansage", vm.Marke);
    }

    [Fact]
    public void The_own_times_cannot_be_changed_while_running()
    {
        var vm = Marked();
        Choose(vm, "eigene");
        vm.Hoechstzeit = "2:00";
        vm.Marken = "0:30 Wasser";
        vm.StartStopCommand.Execute(null);

        vm.Hoechstzeit = "1:00";
        vm.Marken = "0:10 Los";

        Assert.Equal("2:00", vm.Hoechstzeit);
        Assert.Equal("0:30 Wasser", vm.Marken);
        Assert.Equal("2:00", _settings.Get("stoppuhr.hoechstzeit"));
        Assert.Equal("0:30 Wasser", _settings.Get("stoppuhr.zeitmarken"));
        RunFor(TimeSpan.FromSeconds(20));
        Assert.Equal(0, _signal.Played);
        RunFor(TimeSpan.FromSeconds(10));
        Assert.Equal("00:30 – Wasser", vm.Marke);
    }

    [Fact]
    public void A_stopped_time_still_locks_the_vorgabe_until_zuruecksetzen()
    {
        var vm = Marked();
        Choose(vm, "lp-brand-1");
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(30));
        vm.StartStopCommand.Execute(null);

        Choose(vm, "lp-thl-b");
        Assert.Equal("lp-brand-1", Assert.Single(vm.Vorgaben, o => o.IsSelected).Id);
        Choose(vm, "eigene");
        Assert.False(vm.IsEigene);

        vm.ResetCommand.Execute(null);
        Choose(vm, "lp-thl-b");

        Assert.Equal("lp-thl-b", Assert.Single(vm.Vorgaben, o => o.IsSelected).Id);
        Assert.Equal("lp-thl-b", _settings.Get("stoppuhr.vorgabe"));
    }

    [Fact]
    public void The_vorgabe_can_be_changed_only_at_zero()
    {
        var vm = Marked();
        var changes = new List<string?>();
        vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        Assert.True(vm.CanChangeVorgabe);

        vm.StartStopCommand.Execute(null);
        Assert.False(vm.CanChangeVorgabe);
        Assert.Contains(nameof(StoppuhrViewModel.CanChangeVorgabe), changes);

        RunFor(TimeSpan.FromSeconds(5));
        vm.StartStopCommand.Execute(null);
        Assert.False(vm.CanChangeVorgabe);

        changes.Clear();
        vm.ResetCommand.Execute(null);
        Assert.True(vm.CanChangeVorgabe);
        Assert.Contains(nameof(StoppuhrViewModel.CanChangeVorgabe), changes);

        vm.UndoResetCommand.Execute(null);
        Assert.False(vm.CanChangeVorgabe);
    }

    [Fact]
    public void Own_times_ring_with_their_own_text()
    {
        var vm = Marked();
        Choose(vm, "eigene");
        vm.Hoechstzeit = "2:00";
        vm.Marken = "1:30 Wasser am Verteiler";

        Assert.True(vm.IsEigene);
        Assert.False(vm.IsLeistungspruefung);
        Assert.Equal("Eigene Zeitmarken", vm.VorgabeTitle);
        Assert.Equal("Höchstzeit 02:00 · Zeitmarken 01:30", vm.VorgabeTimes);
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(90));
        Assert.Equal("01:30 – Wasser am Verteiler", vm.Marke);
        RunFor(TimeSpan.FromSeconds(31));
        Assert.True(vm.IsUeberschritten);
        Assert.Equal(2, _signal.Played);
    }

    [Fact]
    public void Own_times_that_do_not_read_say_why_and_leave_only_that_part_out()
    {
        var vm = Marked();
        Choose(vm, "eigene");

        vm.Hoechstzeit = "3:75";
        vm.Marken = "1:00";

        Assert.True(vm.HasHoechstzeitError);
        Assert.Equal(EigeneZeiten.HoechstzeitError, vm.HoechstzeitError);
        Assert.False(vm.HasMarkenError);
        Assert.Equal("Zeitmarken 01:00", vm.VorgabeTimes);

        vm.Hoechstzeit = "3:15";
        vm.Marken = "eins";

        Assert.False(vm.HasHoechstzeitError);
        Assert.True(vm.HasMarkenError);
        Assert.StartsWith("„eins“", vm.MarkenError, StringComparison.Ordinal);
        Assert.Equal("Höchstzeit 03:15", vm.VorgabeTimes);
    }

    [Fact]
    public void Changing_only_the_own_hoechstzeit_applies_it()
    {
        var vm = Marked();
        Choose(vm, "eigene");
        vm.Marken = "1:00";

        vm.Hoechstzeit = "2:30";

        Assert.Equal("Höchstzeit 02:30 · Zeitmarken 01:00", vm.VorgabeTimes);
    }

    [Fact]
    public void Own_times_count_only_while_eigene_is_chosen()
    {
        var vm = Marked();
        Choose(vm, "eigene");
        vm.Marken = "0:10 Los";
        vm.Hoechstzeit = "x";

        Choose(vm, "ohne");

        Assert.False(vm.HasHoechstzeitError);
        Assert.False(vm.IsEigene);
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(20));
        Assert.Equal(0, _signal.Played);
    }

    [Fact]
    public void The_choice_and_the_own_times_survive_the_process()
    {
        var vm = Marked();
        Choose(vm, "eigene");
        vm.Hoechstzeit = "4:00";
        vm.Marken = "1:30 Wasser";

        var again = Marked();

        Assert.Equal("eigene", again.Vorgaben.Single(o => o.IsSelected).Id);
        Assert.True(again.IsEigene);
        Assert.Equal("4:00", again.Hoechstzeit);
        Assert.Equal("1:30 Wasser", again.Marken);
        Assert.Equal("Höchstzeit 04:00 · Zeitmarken 01:30", again.VorgabeTimes);

        Choose(again, "lp-thl-b");
        Assert.Equal("lp-thl-b", Marked().Vorgaben.Single(o => o.IsSelected).Id);
    }

    [Fact]
    public void An_unknown_stored_choice_opens_without_marks()
    {
        _settings.Set("stoppuhr.vorgabe", "lp-brand-9");

        Assert.Equal("ohne", Marked().Vorgaben.Single(o => o.IsSelected).Id);
    }

    [Fact]
    public void Only_one_vorgabe_is_chosen_at_a_time()
    {
        var vm = Marked();

        Choose(vm, "lp-brand-2");
        Choose(vm, "lp-thl-a");

        Assert.Equal("lp-thl-a", Assert.Single(vm.Vorgaben, o => o.IsSelected).Id);
    }

    private StoppuhrViewModel Marked() => new(_time, _ticker, _settings, _signal);

    private static void Choose(StoppuhrViewModel vm, string id) => vm.Vorgaben.Single(o => o.Id == id).IsSelected = true;

    // Ticks once a second, as the real ticker does, so every mark sees its own tick.
    private void RunFor(TimeSpan span)
    {
        for (var left = span; left > TimeSpan.Zero; left -= TimeSpan.FromSeconds(1))
        {
            _time.Advance(left < TimeSpan.FromSeconds(1) ? left : TimeSpan.FromSeconds(1));
            _ticker.Tick();
        }
    }

    // TalkBack is told through IScreenReader: Avalonia passes no live region on for a text (#129).
    [Fact]
    public void Start_and_stop_are_said_at_once_with_the_time_it_stopped_at_and_no_second_in_between()
    {
        var vm = new StoppuhrViewModel(_time, _ticker, _settings, _signal, _reader);
        Choose(vm, "ohne");

        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(65));
        _time.Advance(TimeSpan.FromSeconds(2));
        vm.StartStopCommand.Execute(null);

        Assert.Equal([StoppuhrViewModel.GestartetText, "Gestoppt bei 01:07"], _reader.Said);
        Assert.Equal(_reader.Said, _reader.SaidAtOnce);
    }

    [Fact]
    public void A_zeitansage_and_the_hoechstzeit_are_said_at_once_and_once_each()
    {
        var vm = Assert.IsType<StoppuhrViewModel>(new StoppuhrModule()
            .CreateViewModel(new HelperServices(_time, _ticker, _settings, Signal: _signal, ScreenReader: _reader)));
        Choose(vm, "eigene");
        vm.Hoechstzeit = "0:05";
        vm.Marken = "0:02 Wasser am Verteiler";
        vm.StartStopCommand.Execute(null);
        _reader.Said.Clear();
        _reader.SaidAtOnce.Clear();

        RunFor(TimeSpan.FromSeconds(8));

        Assert.Equal(["00:02 – Wasser am Verteiler", StoppuhrViewModel.UeberschrittenText], _reader.Said);
        Assert.Equal(_reader.Said, _reader.SaidAtOnce);
    }

    [Fact]
    public void A_time_that_does_not_read_says_why()
    {
        var vm = new StoppuhrViewModel(_time, _ticker, _settings, _signal, _reader);
        Choose(vm, "eigene");

        vm.Hoechstzeit = "3:75";

        Assert.Equal([EigeneZeiten.HoechstzeitError], _reader.Said);
        Assert.Empty(_reader.SaidAtOnce);
    }

    // Android kills a background app without warning. The view model that comes back is a new
    // one; the clock and the settings on the device are the same (#129).
    private readonly InMemoryHelperSettings _run = new();
    private readonly FakeScreenAwake _awake = new();

    private StoppuhrViewModel Kept(TimeProvider? time = null) => new(time ?? _time, _ticker, _settings, _signal, _reader, _run, _awake);

    // The view model of the process that is killed next: nothing ticks it once it is gone.
    private StoppuhrViewModel Killed() => new(_time, new ManualTicker(), _settings, _signal, _reader, _run, _awake);

    [Fact]
    public void A_running_stoppuhr_is_still_running_after_the_process_was_killed()
    {
        Killed().StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(65));

        var back = Kept();

        Assert.True(back.IsRunning);
        Assert.Equal("STOPP", back.StartStopLabel);
        Assert.Equal("01:05", back.Display);
        Assert.False(back.IsGeschaetzt);
        Assert.False(back.ResetCommand.CanExecute(null));

        _time.Advance(TimeSpan.FromSeconds(5));
        _ticker.Tick();

        Assert.Equal("01:10", back.Display);

        back.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(30));
        _ticker.Tick();

        Assert.Equal("01:10", back.Display);
        Assert.Equal(0, _ticker.SubscriberCount);
    }

    [Fact]
    public void A_kept_run_comes_back_with_its_vorgabe_locked()
    {
        var vm = Killed();
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(20));
        vm.StartStopCommand.Execute(null);

        var back = Kept();

        Assert.False(back.CanChangeVorgabe);
        Choose(back, "lp-brand-2");
        Assert.Equal("ohne", Assert.Single(back.Vorgaben, o => o.IsSelected).Id);
    }

    [Fact]
    public void A_stopped_time_is_still_there_after_the_process_was_killed_and_a_reset_one_is_not()
    {
        var vm = Killed();
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(42));
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromHours(2));

        var back = Kept();

        Assert.False(back.IsRunning);
        Assert.Equal("00:42", back.Display);
        Assert.Equal(0, _ticker.SubscriberCount);

        back.ResetCommand.Execute(null);

        Assert.Equal("00:00", Kept().Display);
    }

    [Fact]
    public void Marks_passed_while_the_app_was_gone_show_but_do_not_ring()
    {
        var vm = Killed();
        vm.Marken = "1:00 Wasser am Verteiler, 2:00";
        vm.Hoechstzeit = "1:30";
        Choose(vm, EigeneZeiten.Id);
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(100));

        var back = Kept();

        Assert.Equal(0, _signal.Played);
        Assert.Equal("01:00 – Wasser am Verteiler", back.Marke);
        Assert.True(back.IsUeberschritten);

        _time.Advance(TimeSpan.FromSeconds(25));
        _ticker.Tick();

        Assert.Equal(1, _signal.Played);
    }

    // The monotonic clock starts over with the phone, so only the wall clock knows how long it was.
    [Fact]
    public void After_a_restart_of_the_phone_the_time_comes_from_its_clock_and_says_so()
    {
        Killed().StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(30));
        var restarted = new FakeTimeProvider(_time.GetUtcNow() + TimeSpan.FromMinutes(10));

        var back = Kept(restarted);

        Assert.True(back.IsRunning);
        Assert.True(back.IsGeschaetzt);
        Assert.Equal("10:30", back.Display);

        restarted.Advance(TimeSpan.FromSeconds(15));

        var again = Kept(restarted);

        // Exact from here on, but still built on the estimate: it says so until ZURÜCKSETZEN.
        Assert.Equal("10:45", again.Display);
        Assert.True(again.IsGeschaetzt);

        again.StartStopCommand.Execute(null);

        Assert.True(Kept(restarted).IsGeschaetzt);

        again.ResetCommand.Execute(null);

        Assert.False(again.IsGeschaetzt);
        Assert.False(Kept(restarted).IsGeschaetzt);
    }

    [Fact]
    public void Only_a_run_that_was_not_stopped_counts_as_kept()
    {
        Assert.False(StoppuhrViewModel.IsRunKept(null));
        Assert.False(StoppuhrViewModel.IsRunKept(_run));
        var vm = Killed();

        vm.StartStopCommand.Execute(null);
        Assert.True(StoppuhrViewModel.IsRunKept(_run));

        vm.StartStopCommand.Execute(null);
        Assert.False(StoppuhrViewModel.IsRunKept(_run));
    }

    [Fact]
    public void Without_settings_for_the_run_nothing_is_kept()
    {
        var vm = new StoppuhrViewModel(_time, _ticker, _settings);
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal("00:00", new StoppuhrViewModel(_time, _ticker, _settings).Display);
        Assert.Null(_settings.Get(StoppuhrViewModel.LaufKey));
    }

    // A run restored on another phone means nothing, so it stays out of Android's backup.
    [Fact]
    public void The_module_keeps_the_run_in_the_settings_that_stay_on_the_device()
    {
        var deviceOnly = new InMemoryHelperSettings();
        var services = new HelperServices(_time, _ticker, _settings, DeviceOnlySettings: deviceOnly, Awake: _awake);
        var vm = Assert.IsType<StoppuhrViewModel>(new StoppuhrModule().CreateViewModel(services));

        vm.StartStopCommand.Execute(null);

        Assert.NotNull(deviceOnly.Get(StoppuhrViewModel.LaufKey));
        Assert.Null(_settings.Get(StoppuhrViewModel.LaufKey));
        Assert.True(_awake.IsOn);
    }

    // A mark passed while the screen was off rang only when it woke: too late in a Leistungsprüfung (#129).
    [Fact]
    public void A_running_stoppuhr_keeps_the_screen_on_and_a_stopped_one_lets_it_go()
    {
        var vm = Kept();
        Assert.False(_awake.IsOn);

        vm.StartStopCommand.Execute(null);

        Assert.Equal([StoppuhrModule.HelperId], _awake.Holders);

        _time.Advance(TimeSpan.FromMinutes(5));
        _ticker.Tick();
        vm.StartStopCommand.Execute(null);

        Assert.False(_awake.IsOn);
        Assert.Equal(1, _awake.Holds);
        Assert.Equal(1, _awake.Releases);
    }

    [Fact]
    public void A_stoppuhr_left_running_lets_the_screen_go_after_half_an_hour()
    {
        var vm = Kept();
        vm.StartStopCommand.Execute(null);

        _time.Advance(StoppuhrViewModel.WachBis - TimeSpan.FromSeconds(1));
        _ticker.Tick();
        Assert.True(_awake.IsOn);

        _time.Advance(TimeSpan.FromSeconds(1));
        _ticker.Tick();

        Assert.False(_awake.IsOn);
        Assert.True(vm.IsRunning);
    }

    [Fact]
    public void A_run_that_comes_back_holds_the_screen_again_unless_it_is_past_half_an_hour()
    {
        Killed().StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromMinutes(1));
        var held = new FakeScreenAwake();

        _ = new StoppuhrViewModel(_time, _ticker, _settings, runSettings: _run, awake: held);

        Assert.True(held.IsOn);

        _time.Advance(StoppuhrViewModel.WachBis);
        var late = new FakeScreenAwake();

        _ = new StoppuhrViewModel(_time, _ticker, _settings, runSettings: _run, awake: late);

        Assert.False(late.IsOn);
    }

    // The stopped time is what gets written down, and ZURÜCKSETZEN sits beside START (#129).
    [Fact]
    public void Zuruecksetzen_can_be_taken_back_until_the_next_start()
    {
        var vm = Kept();
        Assert.False(vm.CanUndoReset);
        Assert.False(vm.UndoResetCommand.CanExecute(null));
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(67));
        vm.StartStopCommand.Execute(null);
        Assert.False(vm.CanUndoReset);
        _reader.Said.Clear();
        _reader.SaidAtOnce.Clear();

        vm.ResetCommand.Execute(null);

        Assert.Equal("00:00", vm.Display);
        Assert.True(vm.CanUndoReset);
        Assert.True(vm.UndoResetCommand.CanExecute(null));

        vm.UndoResetCommand.Execute(null);

        Assert.Equal("01:07", vm.Display);
        Assert.False(vm.CanUndoReset);
        Assert.False(vm.IsRunning);
        Assert.Equal(["Zeit wiederhergestellt. 01:07"], _reader.Said);
        Assert.Equal(_reader.Said, _reader.SaidAtOnce);
        Assert.Equal("01:07", Kept().Display);

        vm.ResetCommand.Execute(null);
        vm.StartStopCommand.Execute(null);

        Assert.False(vm.CanUndoReset);
        vm.UndoResetCommand.Execute(null);
        Assert.Equal("00:00", vm.Display);
    }

    [Fact]
    public void A_second_zuruecksetzen_of_nothing_leaves_the_offer_standing()
    {
        var vm = Kept();
        vm.ResetCommand.Execute(null);
        Assert.False(vm.CanUndoReset);
        vm.StartStopCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(5));
        vm.StartStopCommand.Execute(null);
        vm.ResetCommand.Execute(null);

        vm.ResetCommand.Execute(null);

        Assert.True(vm.CanUndoReset);
        vm.UndoResetCommand.Execute(null);
        Assert.Equal("00:05", vm.Display);
    }

    [Fact]
    public void A_time_taken_back_shows_its_marks_again_without_ringing_and_keeps_its_estimate_line()
    {
        var vm = Kept();
        Choose(vm, "eigene");
        vm.Marken = "1:00 Wasser am Verteiler";
        vm.StartStopCommand.Execute(null);
        RunFor(TimeSpan.FromSeconds(90));
        vm.StartStopCommand.Execute(null);
        vm.IsGeschaetzt = true;
        var marke = vm.Marke;
        var played = _signal.Played;
        Assert.True(vm.HasMarke);

        vm.ResetCommand.Execute(null);
        Assert.False(vm.HasMarke);
        Assert.False(vm.IsGeschaetzt);
        vm.UndoResetCommand.Execute(null);

        Assert.Equal(marke, vm.Marke);
        Assert.True(vm.IsGeschaetzt);
        Assert.Equal(played, _signal.Played);
    }

    // An iPhone's browser gives no tone while the phone is locked: whoever waits for it has to know.
    [Fact]
    public void The_page_says_when_the_tone_does_not_sound_only_where_that_is_so()
    {
        Assert.True(new StoppuhrViewModel(_time, _ticker, signal: new FakeAttentionSignal { OnlyInFront = true }).ZeigtTonNurVorne);
        Assert.False(new StoppuhrViewModel(_time, _ticker, signal: _signal).ZeigtTonNurVorne);
        Assert.False(Vm().ZeigtTonNurVorne);
    }
}
