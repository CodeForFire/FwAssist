using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Zmz.Tests;

public class ZmzViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();

    private static Lagekarte Karte(ZmzLage lage) => Zmzinhalte.Lagen.Single(k => k.Lage == lage);

    [Fact]
    public void Starts_on_the_list_of_lagen()
    {
        var vm = new ZmzViewModel(_settings);

        Assert.Equal(ZmzSeite.Lagen, vm.Seite);
        Assert.True(vm.IsLagen);
        Assert.True(vm.IsLagenListe);
        Assert.False(vm.IsLagekarte);
        Assert.Null(vm.Lage);
    }

    [Fact]
    public void Each_tab_shows_only_itself()
    {
        var vm = new ZmzViewModel(_settings);

        vm.IsFlugunfall = true;
        Assert.Equal([false, true, false, false, false], Flags(vm));

        vm.IsRegeln = true;
        Assert.Equal([false, false, true, false, false], Flags(vm));

        vm.IsSignale = true;
        Assert.Equal([false, false, false, true, false], Flags(vm));

        vm.IsBegriffe = true;
        Assert.Equal([false, false, false, false, true], Flags(vm));

        vm.IsLagen = true;
        Assert.Equal([true, false, false, false, false], Flags(vm));
    }

    [Fact]
    public void A_radio_button_unchecking_itself_leaves_the_tab_alone()
    {
        var vm = new ZmzViewModel(_settings) { IsSignale = true };

        vm.IsSignale = false;
        vm.IsLagen = false;
        vm.IsFlugunfall = false;
        vm.IsRegeln = false;
        vm.IsBegriffe = false;

        Assert.Equal(ZmzSeite.Signale, vm.Seite);
    }

    [Fact]
    public void Choosing_a_lage_opens_its_card_and_all_lagen_closes_it()
    {
        var vm = new ZmzViewModel(_settings);
        var kolonne = Karte(ZmzLage.Kolonne);

        vm.ChooseLageCommand.Execute(kolonne);

        Assert.Same(kolonne, vm.Lage);
        Assert.True(vm.IsLagekarte);
        Assert.False(vm.IsLagenListe);

        vm.ShowAllLagenCommand.Execute(null);

        Assert.Null(vm.Lage);
        Assert.True(vm.IsLagenListe);
    }

    [Fact]
    public void An_open_card_hides_while_another_tab_shows()
    {
        var vm = new ZmzViewModel(_settings);
        vm.ChooseLageCommand.Execute(Karte(ZmzLage.Kaserne));

        vm.IsSignale = true;

        Assert.False(vm.IsLagekarte);
        Assert.False(vm.IsLagenListe);

        vm.IsLagen = true;

        Assert.True(vm.IsLagekarte);
    }

    [Theory]
    [InlineData(ZmzSeite.Flugunfall)]
    [InlineData(ZmzSeite.Begriffe)]
    public void The_tab_survives_a_process_death(ZmzSeite seite)
    {
        _ = new ZmzViewModel(_settings) { Seite = seite };

        Assert.Equal(seite, new ZmzViewModel(_settings).Seite);
    }

    [Fact]
    public void Going_back_to_lagen_survives_a_process_death()
    {
        var vm = new ZmzViewModel(_settings) { IsRegeln = true };

        vm.IsLagen = true;

        Assert.True(new ZmzViewModel(_settings).IsLagen);
    }

    [Fact]
    public void The_open_card_survives_a_process_death()
    {
        var vm = new ZmzViewModel(_settings);
        vm.ChooseLageCommand.Execute(Karte(ZmzLage.Flugfeld));

        Assert.Same(Karte(ZmzLage.Flugfeld), new ZmzViewModel(_settings).Lage);
    }

    [Fact]
    public void Closing_the_card_survives_a_process_death()
    {
        var vm = new ZmzViewModel(_settings);
        vm.ChooseLageCommand.Execute(Karte(ZmzLage.Flugfeld));
        vm.ShowAllLagenCommand.Execute(null);

        Assert.Null(new ZmzViewModel(_settings).Lage);
    }

    [Theory]
    [InlineData("Sechs")]
    [InlineData("9")]
    public void An_unreadable_stored_tab_starts_on_lagen(string stored)
    {
        _settings.Set(ZmzModule.HelperId + ".seite", stored);

        Assert.True(new ZmzViewModel(_settings).IsLagen);
    }

    [Theory]
    [InlineData("Uboot")]
    [InlineData("kaserne")]
    public void An_unknown_stored_lage_opens_the_list(string stored)
    {
        _settings.Set(ZmzModule.HelperId + ".lage", stored);

        Assert.Null(new ZmzViewModel(_settings).Lage);
    }

    [Fact]
    public void Switching_the_tab_tells_the_view_about_everything_that_changed()
    {
        var vm = new ZmzViewModel(_settings);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.IsBegriffe = true;

        Assert.Contains(nameof(vm.Seite), changed);
        Assert.Contains(nameof(vm.IsLagen), changed);
        Assert.Contains(nameof(vm.IsFlugunfall), changed);
        Assert.Contains(nameof(vm.IsRegeln), changed);
        Assert.Contains(nameof(vm.IsSignale), changed);
        Assert.Contains(nameof(vm.IsBegriffe), changed);
        Assert.Contains(nameof(vm.IsLagenListe), changed);
        Assert.Contains(nameof(vm.IsLagekarte), changed);
    }

    [Fact]
    public void Opening_a_card_tells_the_view_about_everything_that_changed()
    {
        var vm = new ZmzViewModel(_settings);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.ChooseLageCommand.Execute(Karte(ZmzLage.Munitionstransport));

        Assert.Contains(nameof(vm.Lage), changed);
        Assert.Contains(nameof(vm.IsLagenListe), changed);
        Assert.Contains(nameof(vm.IsLagekarte), changed);
    }

    [Fact]
    public void The_module_creates_a_working_view_model_without_stored_settings()
    {
        var page = new ZmzModule().CreateViewModel(
            new AppLogic.Helpers.HelperServices(TimeProvider.System, new ManualTicker()));

        Assert.IsType<ZmzViewModel>(page);
    }

    [Fact]
    public void The_module_keeps_the_tab_in_the_phones_settings()
    {
        _settings.Set(ZmzModule.HelperId + ".seite", nameof(ZmzSeite.Signale));

        var page = new ZmzModule().CreateViewModel(
            new AppLogic.Helpers.HelperServices(TimeProvider.System, new ManualTicker(), Settings: _settings));

        Assert.True(Assert.IsType<ZmzViewModel>(page).IsSignale);
    }

    // ANRUFEN opens the dialer with the number filled in; the user still presses call (#199).
    [Fact]
    public void Anrufen_opens_the_dialer_with_the_feldjaeger_number_and_says_nothing()
    {
        var dialer = new FakePhoneDialer();
        var reader = new FakeScreenReader();
        var vm = new ZmzViewModel(_settings, dialer, reader);

        vm.CallFeldjaegerCommand.Execute(null);

        Assert.Equal(["tel:08001909999"], dialer.Dialled.Select(u => u.OriginalString));
        Assert.Null(vm.Status);
        Assert.Empty(reader.Said);
    }

    [Fact]
    public void Anrufen_on_flugunfall_opens_the_dialer_with_the_unfalldienst_number()
    {
        var dialer = new FakePhoneDialer();
        var vm = new ZmzViewModel(_settings, dialer);

        vm.CallUnfalldienstCommand.Execute(null);

        Assert.Equal(["tel:022039086666"], dialer.Dialled.Select(u => u.OriginalString));
        Assert.Null(vm.Status);
    }

    [Fact]
    public void Without_a_dialer_the_page_says_to_dial_by_hand_and_the_screen_reader_says_it_too()
    {
        var dialer = new FakePhoneDialer { Result = false };
        var reader = new FakeScreenReader();
        var vm = new ZmzViewModel(_settings, dialer, reader);

        vm.CallUnfalldienstCommand.Execute(null);

        Assert.Equal("Kein Telefon: Nummer bitte selbst wählen.", vm.Status);
        Assert.True(vm.HasStatus);
        Assert.Equal([Zmzinhalte.KeinTelefon], reader.Said);
    }

    [Fact]
    public void A_phone_without_the_seam_says_the_same()
    {
        var vm = new ZmzViewModel(_settings);

        vm.CallFeldjaegerCommand.Execute(null);

        Assert.Equal(Zmzinhalte.KeinTelefon, vm.Status);
    }

    [Fact]
    public void Another_tab_or_a_dial_that_works_clears_the_status()
    {
        var dialer = new FakePhoneDialer { Result = false };
        var vm = new ZmzViewModel(_settings, dialer);

        vm.CallFeldjaegerCommand.Execute(null);
        vm.IsSignale = true;
        Assert.Null(vm.Status);
        Assert.False(vm.HasStatus);

        vm.CallFeldjaegerCommand.Execute(null);
        dialer.Result = true;
        vm.CallFeldjaegerCommand.Execute(null);
        Assert.Null(vm.Status);
    }

    [Fact]
    public void The_module_hands_the_view_model_the_phones_dialer()
    {
        var dialer = new FakePhoneDialer();

        var page = new ZmzModule().CreateViewModel(
            new AppLogic.Helpers.HelperServices(TimeProvider.System, new ManualTicker(), Dialer: dialer));
        Assert.IsType<ZmzViewModel>(page).CallFeldjaegerCommand.Execute(null);

        Assert.Single(dialer.Dialled);
    }

    private static bool[] Flags(ZmzViewModel vm) =>
        [vm.IsLagen, vm.IsFlugunfall, vm.IsRegeln, vm.IsSignale, vm.IsBegriffe];

    private sealed class ManualTicker : ITicker
    {
        public IDisposable Subscribe(Action onTick) => new Nothing();

        private sealed class Nothing : IDisposable
        {
            public void Dispose()
            {
                // The view model under test never subscribes.
            }
        }
    }
}
