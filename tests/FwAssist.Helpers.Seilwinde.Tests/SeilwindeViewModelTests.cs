using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Seilwinde.Tests;

public class SeilwindeViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    private static string? Line(SeilwindeViewModel vm, string label) =>
        vm.Results.SingleOrDefault(r => r.Label == label)?.Value;

    private static void Choose(SeilwindeViewModel vm, Untergrund untergrund) =>
        vm.Untergruende.Single(u => Equals(u.Wert, untergrund)).IsSelected = true;

    private static void Choose(SeilwindeViewModel vm, Lastart last) =>
        vm.Lasten.Single(l => Equals(l.Wert, last)).IsSelected = true;

    // The worked example of #17: a PKW in Schlamm bis über Achse, 6°, MZ 16.
    private SeilwindeViewModel Pkw(IScreenReader? reader = null)
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly, reader);
        vm.Gewichte[0].IsSelected = true;
        Choose(vm, Untergrund.SchlammAchse);
        vm.Neigung.Text = "6";
        vm.Geraete[0].IsSelected = true;
        return vm;
    }

    [Fact]
    public void Starts_on_ZUGKRAFT_on_Wiese_with_a_rolling_load_and_no_result()
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly);

        Assert.True(vm.IsZugkraft);
        Assert.False(vm.IsUmlenkungen);
        Assert.True(vm.Untergruende.Single(u => Equals(u.Wert, Untergrund.Wiese)).IsSelected);
        Assert.Single(vm.Untergruende, u => u.IsSelected);
        Assert.True(vm.Lasten.Single(l => Equals(l.Wert, Lastart.Rollt)).IsSelected);
        Assert.False(vm.HasZugkraft);
        Assert.False(vm.HasUmlenkung);
        Assert.Empty(vm.Results);
        Assert.NotEmpty(vm.Rechenweg);
    }

    [Fact]
    public void The_worked_example_needs_one_lose_Rolle_and_is_yellow()
    {
        var vm = Pkw();

        Assert.Equal("16,6 kN", vm.Zugkraft);
        Assert.Equal(Umlenkung.LoseRolle, vm.Umlenkung);
        Assert.True(vm.IsGelb);
        Assert.False(vm.IsRot);
        Assert.Equal("1 LOSE ROLLE", vm.Marke);
        Assert.Equal("Direkt: 16 kN, zu wenig. Mit 1 loser Rolle: 28,8 kN an der Last.", vm.Satz);
        Assert.Equal("9,3 kN", Line(vm, "Seilkraft am Gerät"));
        Assert.Equal("16,6 kN", Line(vm, "Anschlagmittel an der Last"));
        Assert.Equal("9,3 kN", Line(vm, "Anschlagmittel am Festpunkt"));
        Assert.Equal("9,3 kN", Line(vm, "Anschlagmittel am Gerät"));
        Assert.Equal("7,5 kN", Line(vm, "Aufrichten aus der Seitenlage"));
        Assert.Equal("Liegen Gerät und Seilende am selben Festpunkt, trägt er 18,6 kN.", vm.GemeinsamText);
        Assert.True(vm.IsLoseRolleGezeichnet);
        Assert.Equal("9,3 kN", vm.StrangKraft);
        Assert.Equal("16,6 kN", vm.LastKraft);
        Assert.True(vm.IsSchlamm);
    }

    [Fact]
    public void A_strong_enough_device_pulls_directly_in_the_normal_colour()
    {
        var vm = Pkw();
        vm.Geraete[2].IsSelected = true;

        Assert.Equal(Umlenkung.Direkt, vm.Umlenkung);
        Assert.False(vm.IsGelb);
        Assert.False(vm.IsRot);
        Assert.Equal("DIREKT", vm.Marke);
        Assert.Equal("Direkt: 50 kN an der Last.", vm.Satz);
        Assert.Null(Line(vm, "Anschlagmittel am Festpunkt"));
        Assert.Equal(string.Empty, vm.GemeinsamText);
        Assert.True(vm.IsDirektGezeichnet);
    }

    [Fact]
    public void When_one_Rolle_is_not_enough_but_two_would_be_it_is_red_with_the_hint()
    {
        var vm = Pkw();
        vm.Gewichte[1].IsSelected = true;
        Choose(vm, Untergrund.SchlammRaeder);

        Assert.Equal("35,8 kN", vm.Zugkraft);
        Assert.True(vm.IsRot);
        Assert.True(vm.IsZweiRollen);
        Assert.False(vm.IsReichtNicht);
        Assert.Equal("REICHT NICHT", vm.Marke);
        Assert.Equal("Mit 1 loser Rolle höchstens 28,8 kN an der Last. Es fehlen 7,0 kN.", vm.Satz);
        Assert.Equal("2 Rollen, 3 Stränge: höchstens 38,8 kN an der Last. Dafür wird eine zweite Rolle gebraucht.", vm.ZweiRollenText);
        Assert.Equal("14,8 kN", Line(vm, "Seilkraft am Gerät"));
        Assert.Equal("mit 2 Rollen, von 16 kN", vm.Results[0].Untertitel);
        Assert.Equal("29,6 kN", Line(vm, "Anschlagmittel an der festen Rolle"));
        Assert.Equal("Liegen Gerät und feste Rolle am selben Festpunkt, trägt er 44,4 kN.", vm.GemeinsamText);
        Assert.True(vm.IsZweiRollenGezeichnet);
    }

    [Fact]
    public void When_even_two_Rollen_are_not_enough_it_is_red_without_the_hint_and_only_the_Last_stays()
    {
        var vm = Pkw();
        Choose(vm, Untergrund.SchlammAufbau);
        vm.Neigung.Text = "10";

        Assert.Equal("47,7 kN", vm.Zugkraft);
        Assert.True(vm.IsRot);
        Assert.True(vm.IsReichtNicht);
        Assert.False(vm.IsZweiRollen);
        Assert.Equal(string.Empty, vm.ZweiRollenText);
        Assert.Equal("Mit 1 loser Rolle höchstens 28,8 kN an der Last, auch mit 2 Rollen nur 38,8 kN. Es fehlen 8,9 kN.", vm.Satz);
        Assert.Equal(["Anschlagmittel an der Last", "Aufrichten aus der Seitenlage"], vm.Results.Select(r => r.Label));
        Assert.False(vm.HasZeichnung);
    }

    [Fact]
    public void A_stronger_device_takes_the_red_back_at_once()
    {
        var vm = Pkw();
        Choose(vm, Untergrund.SchlammAufbau);
        vm.Neigung.Text = "10";
        vm.Geraete[1].IsSelected = true;

        Assert.Equal(Umlenkung.LoseRolle, vm.Umlenkung);
        Assert.False(vm.IsRot);
        Assert.True(vm.IsGelb);
    }

    [Fact]
    public void Without_a_device_the_Zugkraft_shows_without_a_colour()
    {
        var vm = Pkw();
        vm.Nennzugkraft.Text = string.Empty;

        Assert.Equal("16,6 kN", vm.Zugkraft);
        Assert.False(vm.HasUmlenkung);
        Assert.False(vm.IsGelb);
        Assert.False(vm.IsRot);
        Assert.Equal(["Anschlagmittel an der Last", "Aufrichten aus der Seitenlage"], vm.Results.Select(r => r.Label));
    }

    [Fact]
    public void An_empty_Neigung_counts_as_level_ground_and_a_wrong_one_shows_nothing()
    {
        var vm = Pkw();
        vm.Neigung.Text = string.Empty;
        Assert.Equal("15,0 kN", vm.Zugkraft);

        vm.Neigung.Text = "95";
        Assert.False(vm.HasZugkraft);
        Assert.Equal("Von 0 bis 90° möglich.", vm.Neigung.Error);
    }

    [Fact]
    public void A_sliding_load_on_firm_ground_takes_far_more_than_a_rolling_one()
    {
        var vm = Pkw();
        Choose(vm, Untergrund.FesterGrund);
        vm.Neigung.Text = "0";
        Assert.Equal("0,6 kN", vm.Zugkraft);
        Assert.False(vm.IsSchlamm);

        Choose(vm, Lastart.Rutscht);
        Assert.Equal("10,5 kN", vm.Zugkraft);
    }

    [Fact]
    public void Above_45_degrees_the_Heben_hint_appears()
    {
        var vm = Pkw();
        vm.Neigung.Text = "45";
        Assert.DoesNotContain(Seilwindevorgaben.HebenHinweis, vm.Hinweise);

        vm.Neigung.Text = "46";
        Assert.Contains(Seilwindevorgaben.HebenHinweis, vm.Hinweise);
    }

    [Fact]
    public void Above_20_kN_at_the_device_the_Fahrzeug_hint_appears()
    {
        var vm = Pkw();
        vm.Nennzugkraft.Text = "100";
        vm.Neigung.Text = "0";
        vm.Gewicht.Text = "2";
        Assert.Equal("20,0 kN", Line(vm, "Anschlagmittel am Gerät"));
        Assert.DoesNotContain(Seilwindevorgaben.FahrzeugHinweis, vm.Hinweise);

        vm.Gewicht.Text = "2,1";
        Assert.Contains(Seilwindevorgaben.FahrzeugHinweis, vm.Hinweise);
    }

    [Fact]
    public void The_Fahrzeug_hint_names_HRGs_Haltekraefte_not_PWTs_50_kN()
    {
        Assert.Contains("Feststellbremse 40 kN", Seilwindevorgaben.FahrzeugHinweis, StringComparison.Ordinal);
        Assert.Contains("Betriebsbremse 80 kN", Seilwindevorgaben.FahrzeugHinweis, StringComparison.Ordinal);
        Assert.Contains("Hinterachse nur 20 kN", Seilwindevorgaben.FahrzeugHinweis, StringComparison.Ordinal);
        Assert.DoesNotContain("50 kN", Seilwindevorgaben.FahrzeugHinweis, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_Anschlagmittel_of_the_worked_example_gets_the_smallest_Rundschlinge()
    {
        var vm = Pkw();

        Assert.True(vm.HasRundschlingen);
        Assert.Equal(["An der Last", "Am Festpunkt", "Am Gerät"], vm.Rundschlingen.Select(r => r.Label));
        Assert.False(vm.Rundschlingen[0].HasUntertitel);
        Assert.True(vm.Rundschlingen[1].HasUntertitel);
        Assert.Equal("Seilende", vm.Rundschlingen[1].Untertitel);
        Assert.Equal("Am Festpunkt, Seilende, 9,3 kN = 1,0 t: direkt violett, geschnürt grün, U-förmig violett", vm.Rundschlingen[1].Name);
        var last = vm.Rundschlingen[0];
        Assert.Equal("16,6 kN = 1,7 t", last.Wert);
        Assert.Equal(["direkt", "geschnürt", "U-förmig"], last.Felder.Select(f => f.Art));
        Assert.Equal(["GRÜN", "GELB", "VIOLETT"], last.Felder.Select(f => f.Text));
        Assert.Equal(
            [Rundschlingenfarbe.Gruen, Rundschlingenfarbe.Gelb, Rundschlingenfarbe.Violett],
            last.Felder.Select(f => f.Farbe));
        Assert.Equal("An der Last, 16,6 kN = 1,7 t: direkt grün, geschnürt gelb, U-förmig violett", last.Name);
        Assert.Equal(["VIOLETT", "GRÜN", "VIOLETT"], vm.Rundschlingen[2].Felder.Select(f => f.Text));
    }

    [Fact]
    public void Every_Rundschlinge_on_screen_is_worked_through_in_the_Rechenweg()
    {
        var vm = Pkw();
        var rechenweg = string.Join("\n", vm.Rechenweg);

        Assert.All(vm.Rundschlingen, r =>
        {
            Assert.Contains(r.Wert.Replace(" = ", " ÷ 9,81 kN/t = ", StringComparison.Ordinal), rechenweg, StringComparison.Ordinal);
            Assert.All(r.Felder, f => Assert.Contains(
                $"{f.Art} {f.Text}", rechenweg, StringComparison.OrdinalIgnoreCase));
        });
    }

    [Fact]
    public void A_refused_Neigung_names_no_Rundschlinge_anywhere()
    {
        var vm = Pkw();
        vm.Neigung.Text = "95";

        Assert.False(vm.HasRundschlingen);
        Assert.DoesNotContain(vm.Rechenweg, z => z.StartsWith("Rundschlinge für", StringComparison.Ordinal));
    }

    [Fact]
    public void Two_Rollen_give_the_feste_Rolle_its_own_Rundschlinge()
    {
        var vm = Pkw();
        vm.Gewicht.Text = "1,7";
        Choose(vm, Untergrund.SchlammRaeder);

        Assert.Equal(["An der Last", "An der festen Rolle", "Am Gerät"], vm.Rundschlingen.Select(r => r.Label));
        Assert.Equal("29,6 kN = 3,1 t", vm.Rundschlingen[1].Wert);
    }

    [Fact]
    public void Without_a_device_only_the_Last_gets_a_Rundschlinge_and_without_a_Gewicht_none()
    {
        var vm = Pkw();
        vm.Nennzugkraft.Text = string.Empty;
        Assert.Equal("An der Last", Assert.Single(vm.Rundschlingen).Label);

        vm.Gewicht.Text = string.Empty;
        Assert.False(vm.HasRundschlingen);
    }

    [Fact]
    public void A_load_no_Rundschlinge_carries_says_KEINE_without_a_colour()
    {
        var vm = Pkw();
        vm.Nennzugkraft.Text = "500";
        vm.Gewicht.Text = "15";

        var felder = vm.Rundschlingen[0].Felder;
        Assert.Equal(["KEINE", "KEINE", "ORANGE"], felder.Select(f => f.Text));
        Assert.False(felder[0].HasFarbe);
        Assert.Equal("direkt reicht keine Rundschlinge", felder[0].Name);
    }

    [Fact]
    public void UMLENKUNGEN_lists_HRGs_Festpunkte()
    {
        Assert.Contains(SeilwindeViewModel.Festpunkte, f => f.Label == "Baum Ø 40 cm" && f.Value == "53 kN");
        Assert.Contains(SeilwindeViewModel.Festpunkte, f => f.Untertitel == "Feststellbremse" && f.Value == "40 kN");
        Assert.Contains(SeilwindeViewModel.Festpunkte, f => f.Label == "HLF 14 t, seitlich" && f.Value == "20 kN");
        Assert.Contains(SeilwindeViewModel.Festpunkte, f => f.Label == "Leitplankenpfosten" && f.Value == "20 kN");
    }

    [Fact]
    public void Inputs_choices_and_tab_survive_a_new_view_model()
    {
        var vm = Pkw();
        Choose(vm, Lastart.Rutscht);
        vm.IsUmlenkungen = true;

        var again = new SeilwindeViewModel(_settings, _deviceOnly);

        Assert.True(again.IsUmlenkungen);
        Assert.Equal("1,5", again.Gewicht.Text);
        Assert.Equal("6", again.Neigung.Text);
        Assert.Equal("16", again.Nennzugkraft.Text);
        Assert.True(again.Untergruende.Single(u => Equals(u.Wert, Untergrund.SchlammAchse)).IsSelected);
        Assert.True(again.Lasten.Single(l => Equals(l.Wert, Lastart.Rutscht)).IsSelected);
        Assert.Equal("16,6 kN", again.Zugkraft);
    }

    [Fact]
    public void A_stored_value_that_is_not_a_choice_opens_the_defaults()
    {
        _settings.Set("seilwinde.untergrund", "Moor");
        _settings.Set("seilwinde.last", "99");
        _settings.Set("seilwinde.seite", "Karte");

        var vm = new SeilwindeViewModel(_settings, _deviceOnly);

        Assert.Equal(Untergrund.Wiese, vm.Untergrund);
        Assert.Equal(Lastart.Rollt, vm.Last);
        Assert.Equal(SeilwindeSeite.Zugkraft, vm.Seite);
    }

    [Fact]
    public void A_RadioButton_writing_false_changes_nothing()
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly) { IsZugkraft = false };
        Assert.True(vm.IsZugkraft);

        vm.Untergruende[0].IsSelected = false;
        Assert.Equal(Untergrund.Wiese, vm.Untergrund);
    }

    [Fact]
    public void Reset_clears_Gewicht_and_Neigung_keeps_the_device_and_can_be_undone()
    {
        var vm = Pkw();

        vm.ResetCommand.Execute(null);

        Assert.Empty(vm.Gewicht.Text);
        Assert.Empty(vm.Neigung.Text);
        Assert.Equal("16", vm.Nennzugkraft.Text);
        Assert.False(vm.HasZugkraft);
        Assert.True(vm.Undo.CanUndo);

        vm.Undo.UndoCommand.Execute(null);
        Assert.Equal("16,6 kN", vm.Zugkraft);
    }

    [Fact]
    public void A_screen_reader_hears_the_state_in_words_not_only_its_colour()
    {
        var reader = new FakeScreenReader();
        var vm = Pkw(reader);
        reader.Said.Clear();

        vm.Neigung.Text = "7";

        var said = Assert.Single(reader.Said);
        Assert.StartsWith("Benötigte Zugkraft 16,9 kN. 1 LOSE ROLLE. Direkt: 16 kN, zu wenig. Mit 1 loser Rolle: 28,8 kN an der Last. Seilkraft", said, StringComparison.Ordinal);
        Assert.Equal("16,9 kN", vm.Zugkraft);
    }

    [Fact]
    public void A_screen_reader_hears_the_two_Rollen_hint()
    {
        var reader = new FakeScreenReader();
        var vm = Pkw(reader);
        vm.Gewichte[1].IsSelected = true;
        reader.Said.Clear();

        Choose(vm, Untergrund.SchlammRaeder);

        Assert.Contains("Dafür wird eine zweite Rolle gebraucht.", Assert.Single(reader.Said), StringComparison.Ordinal);
    }

    [Fact]
    public void The_NUR_EIN_HINWEIS_text_says_it_is_no_official_rule() =>
        Assert.Equal(
            "Keine amtliche Vorgabe. Ob die Werte an dieser Einsatzstelle gelten, vor Ort selbst prüfen.",
            SeilwindeViewModel.NurEinHinweis);

    [Fact]
    public void The_Heben_hint_shows_before_a_device_is_chosen_too()
    {
        var vm = Pkw();
        vm.Nennzugkraft.Text = string.Empty;
        vm.Neigung.Text = "45";
        Assert.Empty(vm.Hinweise);

        vm.Neigung.Text = "46";
        Assert.Equal([Seilwindevorgaben.HebenHinweis], vm.Hinweise);
    }

    [Fact]
    public void A_choice_set_in_the_view_model_checks_its_button()
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly) { Untergrund = Untergrund.Acker, Last = Lastart.Rutscht };

        Assert.Equal([Untergrund.Acker], vm.Untergruende.Where(u => u.IsSelected).Select(u => u.Wert));
        Assert.Equal([Lastart.Rutscht], vm.Lasten.Where(l => l.IsSelected).Select(l => l.Wert));
        Assert.Equal("Acker", _settings.Get("seilwinde.untergrund"));
        Assert.Equal("Rutscht", _settings.Get("seilwinde.last"));
    }

    [Fact]
    public void Only_a_button_with_a_second_line_shows_it()
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly);

        Assert.False(vm.Untergruende[0].HasUntertitel);
        Assert.True(vm.Untergruende.Single(u => Equals(u.Wert, Untergrund.SchlammAchse)).HasUntertitel);
        Assert.Equal("Schlamm bis über Achse", vm.Untergruende.Single(u => Equals(u.Wert, Untergrund.SchlammAchse)).Name);
    }

    [Fact]
    public void A_result_line_shows_its_second_line_only_when_it_has_one()
    {
        var vm = Pkw();

        Assert.Equal("von 16 kN Nennzugkraft", vm.Results[0].Untertitel);
        Assert.True(vm.Results[0].HasUntertitel);
        Assert.False(vm.Results.Single(r => r.Label == "Anschlagmittel an der Last").HasUntertitel);
    }

    [Fact]
    public void Typing_after_a_reset_ends_the_offer_to_undo_it()
    {
        var vm = Pkw();
        vm.ResetCommand.Execute(null);

        vm.Gewicht.Text = "2";

        Assert.False(vm.Undo.CanUndo);
    }

    [Fact]
    public void A_chip_stays_checked_while_its_field_holds_its_value()
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly);

        vm.Gewicht.Text = "1,50";
        Assert.Equal(["PKW"], vm.Gewichte.Where(g => g.IsSelected).Select(g => g.Label));
        Assert.Equal("1,50", vm.Gewicht.Text);

        vm.Gewicht.Text = "1,6";
        Assert.DoesNotContain(vm.Gewichte, g => g.IsSelected);

        vm.Geraete[2].IsSelected = true;
        Assert.Equal("50", vm.Nennzugkraft.Text);
        Assert.Equal([false, false, true], vm.Geraete.Select(g => g.IsSelected));

        vm.Geraete[0].IsSelected = true;
        Assert.Equal("16", vm.Nennzugkraft.Text);
        Assert.Equal([true, false, false], vm.Geraete.Select(g => g.IsSelected));
    }

    [Fact]
    public void A_reset_clears_the_checked_weight_chip_and_keeps_the_device()
    {
        var vm = Pkw();
        vm.Gewichte[0].IsSelected = true;

        vm.ResetCommand.Execute(null);

        Assert.DoesNotContain(vm.Gewichte, g => g.IsSelected);
        Assert.True(vm.Geraete[0].IsSelected);
    }

    [Fact]
    public void The_result_bar_names_the_zugkraft_and_the_mark()
    {
        var vm = Pkw();
        Assert.Equal($"Benötigte Zugkraft {vm.Zugkraft}, {vm.Marke}. Zum Ergebnis.", vm.LeisteName);

        vm.Nennzugkraft.Text = string.Empty;
        Assert.Equal($"Benötigte Zugkraft {vm.Zugkraft}. Zum Ergebnis.", vm.LeisteName);
    }

    [Fact]
    public void The_chips_fill_their_field_as_typed()
    {
        var vm = new SeilwindeViewModel(_settings, _deviceOnly);
        foreach (var (chip, text) in vm.Gewichte.Zip(["1,5", "1,7", "3", "18", "26", "32"]))
        {
            chip.IsSelected = true;
            Assert.Equal(text, vm.Gewicht.Text);
        }

        Assert.Equal("PKW, 1,5 t", vm.Gewichte[0].Name);
        Assert.Equal("1,5 t", vm.Gewichte[0].Untertitel);
        Assert.True(vm.Gewichte[0].HasUntertitel);
        Assert.False(vm.Geraete[0].HasUntertitel);
        Assert.Equal(["MZ 16", "MZ 32", "WINDE 50"], vm.Geraete.Select(g => g.Name));
    }

    // What is measured at an Einsatz never goes into Android's backup: the module names the keys, the
    // shell moves an old value out of it at startup, a newer one on the phone wins, and what is typed
    // stays on the phone (#226, #237).
    [Fact]
    public void The_measurements_move_out_of_the_backup_and_stay_on_the_phone()
    {
        Assert.Equal(["seilwinde.gewicht", "seilwinde.neigung"], SeilwindeViewModel.DeviceOnlyKeys);
        _settings.Set("seilwinde.gewicht", "12");
        _settings.Set("seilwinde.neigung", "7");
        _deviceOnly.Set("seilwinde.neigung", "9");

        HelperSettingsMigration.MoveOutOfBackup(_settings, _deviceOnly, new SeilwindeModule().DeviceOnlyKeys);
        var vm = Assert.IsType<SeilwindeViewModel>(new SeilwindeModule().CreateViewModel(
            new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly)));

        Assert.Equal("12", vm.Gewicht.Text);
        Assert.Equal("9", vm.Neigung.Text);
        Assert.Equal("12", _deviceOnly.Get("seilwinde.gewicht"));
        Assert.All(SeilwindeViewModel.DeviceOnlyKeys, key => Assert.True(string.IsNullOrEmpty(_settings.Get(key)), key));

        vm.Neigung.Text = "8";
        Assert.Equal("8", _deviceOnly.Get("seilwinde.neigung"));
        Assert.Equal(string.Empty, _settings.Get("seilwinde.neigung"));

        // The crew's own equipment may still go into the backup.
        vm.Nennzugkraft.Text = "50";
        Assert.Equal("50", _settings.Get("seilwinde.nennzugkraft"));
        Assert.Null(_deviceOnly.Get("seilwinde.nennzugkraft"));
    }

    private sealed class NoTicker : ITicker
    {
        public IDisposable Subscribe(Action onTick) => throw new NotSupportedException();
    }
}
