using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Tuis.Tests;

public class TuisViewModelTests
{
    private readonly RecordingSettings _settings = new();
    private readonly RecordingSettings _deviceOnly = new();

    private TuisViewModel Create(IPhoneDialer? dialer = null, IScreenReader? reader = null) =>
        new(_settings, _deviceOnly, dialer, reader);

    private static AngabeFeld Feld(TuisViewModel vm, Angabe angabe) => vm.Angaben.Single(f => f.Angabe == angabe);

    private static bool[] Flags(TuisViewModel vm) => [vm.IsStufen, vm.IsAnfordern, vm.IsBereithalten];

    [Fact]
    public void Starts_on_stufen_with_the_other_leitstellen_folded_and_an_empty_form()
    {
        var vm = Create();

        Assert.Equal(TuisSeite.Stufen, vm.Seite);
        Assert.Equal([true, false, false], Flags(vm));
        Assert.False(vm.WeitereSichtbar);
        Assert.Equal(Tuisinhalte.WeitereZeigen, vm.WeitereLabel);
        Assert.False(vm.FragtLoeschen);
        Assert.True(vm.IsNichtFragend);
        Assert.Null(vm.Status);
        Assert.False(vm.HasStatus);
        Assert.Equal(Tuisinhalte.Angaben, vm.Angaben.Select(f => f.Angabe));
        Assert.All(vm.Angaben, f =>
        {
            Assert.Equal(string.Empty, f.Text);
            Assert.False(f.Durchgegeben);
        });
    }

    [Fact]
    public void Each_tab_shows_only_itself()
    {
        var vm = Create();

        vm.IsAnfordern = true;
        Assert.Equal([false, true, false], Flags(vm));

        vm.IsBereithalten = true;
        Assert.Equal([false, false, true], Flags(vm));

        vm.IsStufen = true;
        Assert.Equal([true, false, false], Flags(vm));
    }

    [Fact]
    public void A_radio_button_unchecking_itself_leaves_the_tab_alone()
    {
        var vm = Create();
        vm.IsAnfordern = true;

        vm.IsAnfordern = false;
        vm.IsStufen = false;
        vm.IsBereithalten = false;

        Assert.Equal(TuisSeite.Anfordern, vm.Seite);
    }

    [Theory]
    [InlineData(TuisSeite.Stufen)]
    [InlineData(TuisSeite.Anfordern)]
    [InlineData(TuisSeite.Bereithalten)]
    public void The_tab_survives_a_process_death(TuisSeite seite)
    {
        var vm = Create();
        vm.Seite = seite == TuisSeite.Bereithalten ? TuisSeite.Anfordern : TuisSeite.Bereithalten;
        vm.Seite = seite;

        Assert.Equal(seite, Create().Seite);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Lagen")]
    [InlineData("7")]
    public void An_unreadable_stored_tab_starts_on_stufen(string stored)
    {
        _settings.Set("tuis.seite", stored);

        Assert.Equal(TuisSeite.Stufen, Create().Seite);
    }

    [Fact]
    public void The_tab_is_kept_in_the_settings_and_the_form_only_on_the_device()
    {
        var vm = Create();
        vm.Seite = TuisSeite.Bereithalten;
        foreach (var feld in vm.Angaben)
        {
            feld.Text = "x";
            feld.Durchgegeben = true;
        }

        Assert.Equal(["tuis.seite"], _settings.Values.Keys);
        Assert.Equal(Tuisinhalte.Angaben.Count * 2, _deviceOnly.Values.Count);
        Assert.All(_deviceOnly.Values.Keys, k => Assert.StartsWith("tuis.", k, StringComparison.Ordinal));
    }

    [Fact]
    public void Every_field_and_tick_survives_the_process_being_killed()
    {
        var vm = Create();
        Feld(vm, Angabe.UnNummer).Text = "1203";
        Feld(vm, Angabe.UnNummer).Durchgegeben = true;
        Feld(vm, Angabe.Gefahrnummer).Text = "X423";
        Feld(vm, Angabe.Menge).Text = "Tankfahrzeug, 3 Kammern";
        Feld(vm, Angabe.Rueckruf).Durchgegeben = true;

        var again = Create();

        Assert.Equal("1203", Feld(again, Angabe.UnNummer).Text);
        Assert.True(Feld(again, Angabe.UnNummer).Durchgegeben);
        Assert.Equal("X423", Feld(again, Angabe.Gefahrnummer).Text);
        Assert.False(Feld(again, Angabe.Gefahrnummer).Durchgegeben);
        Assert.Equal("Tankfahrzeug, 3 Kammern", Feld(again, Angabe.Menge).Text);
        Assert.Equal(string.Empty, Feld(again, Angabe.Rueckruf).Text);
        Assert.True(Feld(again, Angabe.Rueckruf).Durchgegeben);
        Assert.Equal(string.Empty, Feld(again, Angabe.Stoff).Text);
    }

    [Fact]
    public void Every_keystroke_is_written_at_once()
    {
        var feld = Feld(Create(), Angabe.Stoff);

        feld.Text = "B";
        Assert.Equal("B", _deviceOnly.Get("tuis.angabe.Stoff"));
        feld.Text = "Be";
        Assert.Equal("Be", _deviceOnly.Get("tuis.angabe.Stoff"));
        feld.Durchgegeben = true;
        Assert.Equal("1", _deviceOnly.Get("tuis.haken.Stoff"));
        feld.Durchgegeben = false;
        Assert.Equal(string.Empty, _deviceOnly.Get("tuis.haken.Stoff"));
    }

    [Fact]
    public void A_field_keeps_at_most_its_maximum_typed_or_stored()
    {
        var feld = Feld(Create(), Angabe.Personen);

        feld.Text = new string('a', AngabeFeld.MaxLength + 5);
        Assert.Equal(AngabeFeld.MaxLength, feld.Text.Length);
        Assert.Equal(AngabeFeld.MaxLength, _deviceOnly.Get("tuis.angabe.Personen")?.Length);

        _deviceOnly.Set("tuis.angabe.Personen", new string('b', AngabeFeld.MaxLength * 3));
        Assert.Equal(new string('b', AngabeFeld.MaxLength), Feld(Create(), Angabe.Personen).Text);
    }

    // CodeRabbit on #207: a cut at MaxLength UTF-16 units must not keep half of an emoji.
    [Fact]
    public void The_maximum_never_splits_a_character_in_two()
    {
        var feld = Feld(Create(), Angabe.Personen);
        var fast = new string('a', AngabeFeld.MaxLength - 1);

        feld.Text = fast + "\U0001F525";
        Assert.Equal(fast, feld.Text);
        Assert.Equal(fast, _deviceOnly.Get("tuis.angabe.Personen"));

        feld.Text = new string('a', AngabeFeld.MaxLength - 2) + "\U0001F525";
        Assert.Equal(AngabeFeld.MaxLength, feld.Text.Length);
        Assert.True(char.IsLowSurrogate(feld.Text[^1]));
    }

    [Fact]
    public void A_half_character_left_by_the_text_box_or_the_store_is_dropped()
    {
        var feld = Feld(Create(), Angabe.Stoff);
        var halb = "Benzin" + "\U0001F525"[0];

        feld.Text = halb;
        Assert.Equal("Benzin", feld.Text);
        Assert.Equal("Benzin", _deviceOnly.Get("tuis.angabe.Stoff"));

        _deviceOnly.Set("tuis.angabe.Stoff", halb);
        Assert.Equal("Benzin", Feld(Create(), Angabe.Stoff).Text);
    }

    // CodeRabbit on #207: a tick says this value was passed on. A corrected value was not.
    [Fact]
    public void Correcting_a_ticked_field_clears_its_tick_in_the_store_too()
    {
        var feld = Feld(Create(), Angabe.UnNummer);
        feld.Text = "1203";
        feld.Durchgegeben = true;

        feld.Text = "1202";

        Assert.False(feld.Durchgegeben);
        Assert.False(Feld(Create(), Angabe.UnNummer).Durchgegeben);
        Assert.Equal("1202", Feld(Create(), Angabe.UnNummer).Text);
    }

    [Fact]
    public void A_stored_tick_other_than_one_is_not_ticked()
    {
        _deviceOnly.Set("tuis.haken.Stoff", "true");

        Assert.False(Feld(Create(), Angabe.Stoff).Durchgegeben);
    }

    [Fact]
    public void Zuruecksetzen_asks_first_and_clears_nothing()
    {
        var vm = Create();
        Feld(vm, Angabe.Stoff).Text = "Benzin";
        Feld(vm, Angabe.Stoff).Durchgegeben = true;

        vm.ZuruecksetzenCommand.Execute(null);

        Assert.True(vm.FragtLoeschen);
        Assert.False(vm.IsNichtFragend);
        Assert.Equal("Benzin", Feld(vm, Angabe.Stoff).Text);
        Assert.True(Feld(vm, Angabe.Stoff).Durchgegeben);
    }

    [Fact]
    public void Behalten_keeps_everything()
    {
        var reader = new FakeScreenReader();
        var vm = Create(reader: reader);
        Feld(vm, Angabe.Stoff).Text = "Benzin";
        Feld(vm, Angabe.Stoff).Durchgegeben = true;

        vm.ZuruecksetzenCommand.Execute(null);
        vm.BehaltenCommand.Execute(null);

        Assert.False(vm.FragtLoeschen);
        Assert.True(vm.IsNichtFragend);
        Assert.Equal("Benzin", Feld(vm, Angabe.Stoff).Text);
        Assert.True(Feld(Create(), Angabe.Stoff).Durchgegeben);
        Assert.Empty(reader.Said);
    }

    [Fact]
    public void Wirklich_loeschen_empties_every_field_and_tick_in_the_store_too_and_says_so()
    {
        var reader = new FakeScreenReader();
        var vm = Create(reader: reader);
        foreach (var feld in vm.Angaben)
        {
            feld.Text = "Angabe";
            feld.Durchgegeben = true;
        }

        vm.ZuruecksetzenCommand.Execute(null);
        vm.WirklichLoeschenCommand.Execute(null);

        Assert.False(vm.FragtLoeschen);
        Assert.All(vm.Angaben, f =>
        {
            Assert.Equal(string.Empty, f.Text);
            Assert.False(f.Durchgegeben);
        });
        Assert.All(_deviceOnly.Values.Values, v => Assert.Equal(string.Empty, v));
        Assert.All(Create().Angaben, f =>
        {
            Assert.Equal(string.Empty, f.Text);
            Assert.False(f.Durchgegeben);
        });
        Assert.Equal([Tuisinhalte.Geloescht], reader.Said);
    }

    [Fact]
    public void The_other_leitstellen_fold_out_and_back_and_start_folded_again()
    {
        var vm = Create();

        vm.ToggleWeitereCommand.Execute(null);
        Assert.True(vm.WeitereSichtbar);
        Assert.Equal(Tuisinhalte.WeitereAusblenden, vm.WeitereLabel);

        vm.ToggleWeitereCommand.Execute(null);
        Assert.False(vm.WeitereSichtbar);
        Assert.Equal(Tuisinhalte.WeitereZeigen, vm.WeitereLabel);

        vm.ToggleWeitereCommand.Execute(null);
        Assert.False(Create().WeitereSichtbar);
    }

    [Fact]
    public void Folding_tells_the_view_about_the_label()
    {
        var vm = Create();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.ToggleWeitereCommand.Execute(null);

        Assert.Contains(nameof(TuisViewModel.WeitereSichtbar), changed);
        Assert.Contains(nameof(TuisViewModel.WeitereLabel), changed);
    }

    [Fact]
    public void Switching_the_tab_tells_the_view_about_every_tab()
    {
        var vm = Create();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.IsBereithalten = true;

        Assert.Contains(nameof(TuisViewModel.IsStufen), changed);
        Assert.Contains(nameof(TuisViewModel.IsAnfordern), changed);
        Assert.Contains(nameof(TuisViewModel.IsBereithalten), changed);
    }

    [Fact]
    public void Asking_tells_the_view_about_both_states()
    {
        var vm = Create();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.ZuruecksetzenCommand.Execute(null);

        Assert.Contains(nameof(TuisViewModel.FragtLoeschen), changed);
        Assert.Contains(nameof(TuisViewModel.IsNichtFragend), changed);
    }

    [Fact]
    public void Anrufen_opens_the_dialer_with_the_national_response_center_and_says_nothing()
    {
        var dialer = new FakePhoneDialer();
        var reader = new FakeScreenReader();
        var vm = Create(dialer, reader);

        vm.CallCommand.Execute(Tuisinhalte.NationalResponseCenter);

        Assert.Equal("tel:+496216043333", Assert.Single(dialer.Dialled).OriginalString);
        Assert.Null(vm.Status);
        Assert.Empty(reader.Said);
    }

    [Fact]
    public void Anrufen_dials_every_other_leitstelle_by_its_own_number()
    {
        var dialer = new FakePhoneDialer();
        var vm = Create(dialer);

        foreach (var zentrale in Tuisinhalte.WeitereLeitstellen)
        {
            vm.CallCommand.Execute(zentrale);
        }

        Assert.Equal(
            Tuisinhalte.WeitereLeitstellen.Select(z => "tel:" + z.Nummer.Replace(" ", string.Empty, StringComparison.Ordinal)),
            dialer.Dialled.Select(u => u.OriginalString));
    }

    [Fact]
    public void Without_a_dialer_anrufen_says_to_dial_by_hand_every_time()
    {
        var reader = new FakeScreenReader();
        var vm = Create(new FakePhoneDialer { Result = false }, reader);

        vm.CallCommand.Execute(Tuisinhalte.NationalResponseCenter);
        Assert.Equal(Tuisinhalte.KeinTelefon, vm.Status);
        Assert.True(vm.HasStatus);

        vm.CallCommand.Execute(Tuisinhalte.NationalResponseCenter);
        Assert.Equal([Tuisinhalte.KeinTelefon, Tuisinhalte.KeinTelefon], reader.Said);
    }

    [Fact]
    public void With_no_dialer_at_all_anrufen_says_to_dial_by_hand()
    {
        var vm = Create();

        vm.CallCommand.Execute(Tuisinhalte.WeitereLeitstellen[0]);

        Assert.Equal(Tuisinhalte.KeinTelefon, vm.Status);
    }

    [Fact]
    public void Another_tab_clears_the_status()
    {
        var vm = Create(new FakePhoneDialer { Result = false });
        vm.IsAnfordern = true;
        vm.CallCommand.Execute(Tuisinhalte.NationalResponseCenter);

        vm.IsStufen = true;

        Assert.Null(vm.Status);
    }

    [Fact]
    public void The_module_creates_a_working_view_model_without_stored_settings()
    {
        var vm = Assert.IsType<TuisViewModel>(
            new TuisModule().CreateViewModel(new HelperServices(TimeProvider.System, new ManualTicker())));

        Feld(vm, Angabe.Stoff).Text = "Benzin";

        Assert.Equal("Benzin", Feld(vm, Angabe.Stoff).Text);
    }

    [Fact]
    public void The_module_keeps_the_form_in_the_device_only_settings()
    {
        var services = new HelperServices(TimeProvider.System, new ManualTicker(), Settings: _settings, DeviceOnlySettings: _deviceOnly);
        var vm = Assert.IsType<TuisViewModel>(new TuisModule().CreateViewModel(services));

        Feld(vm, Angabe.Stoff).Text = "Benzin";
        vm.Seite = TuisSeite.Anfordern;

        Assert.Equal("Benzin", _deviceOnly.Get("tuis.angabe.Stoff"));
        Assert.Null(_settings.Get("tuis.angabe.Stoff"));
        Assert.Equal("Anfordern", _settings.Get("tuis.seite"));
    }

    [Fact]
    public void The_module_is_the_tuis_helper_under_gefahrgut()
    {
        var module = new TuisModule();

        Assert.Equal("tuis", module.Id);
        Assert.Equal("TUIS", module.Title);
        Assert.Equal(HelperCategory.Gefahrgut, module.Category);
        Assert.False(string.IsNullOrWhiteSpace(module.Summary));
        Assert.StartsWith("F0 M", module.IconPathData, StringComparison.Ordinal);
    }

    [Fact]
    public void A_field_names_itself_and_its_tick_for_a_screen_reader()
    {
        var feld = Feld(Create(), Angabe.Rueckruf);

        Assert.Equal("Rückrufnummer der Einsatzleitung", feld.Label);
        Assert.Equal("Rückrufnummer der Einsatzleitung durchgegeben", feld.HakenName);
        Assert.Equal("RÜCKRUFNUMMER DER EINSATZLEITUNG", feld.Ueberschrift);
        Assert.True(feld.IsZiffern);
    }

    [Fact]
    public void Rehydrate_needs_a_store()
    {
        Assert.Throws<ArgumentNullException>(() => AngabeFeld.Rehydrate(Angabe.Stoff, null!));
    }

    [Fact]
    public void The_view_model_needs_both_stores()
    {
        Assert.Throws<ArgumentNullException>(() => new TuisViewModel(null!, _deviceOnly));
        Assert.Throws<ArgumentNullException>(() => new TuisViewModel(_settings, null!));
    }

    [Fact]
    public void Anrufen_needs_a_notrufzentrale()
    {
        var vm = Create();

        Assert.Throws<ArgumentNullException>(() => vm.CallCommand.Execute(null));
    }

    /// <summary>An <see cref="IHelperSettings"/> whose values a test can read all at once.</summary>
    private sealed class RecordingSettings : IHelperSettings
    {
        public Dictionary<string, string> Values { get; } = new(StringComparer.Ordinal);

        public string? Get(string key) => Values.GetValueOrDefault(key);

        public void Set(string key, string value) => Values[key] = value;

        public void Set(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            foreach (var (key, value) in values)
            {
                Values[key] = value;
            }
        }

        public bool TrySetNow(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            Set(values);
            return true;
        }
    }
}
