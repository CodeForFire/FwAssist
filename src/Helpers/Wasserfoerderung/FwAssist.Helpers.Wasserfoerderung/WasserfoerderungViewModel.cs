using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// The Wasserförderung über lange Schlauchstrecken (#14): on PLANEN the route is laid on the map, on
/// ABFAHREN it is driven and recorded. Both calculate with the same settings and show the same
/// result. All of it is kept in the device-only settings: where water is taken and needed is
/// Einsatz data.
/// </summary>
public sealed partial class WasserfoerderungViewModel : ObservableObject, IHelperPage, IMitAbkuerzungen
{
    private const string SeiteKey = WasserfoerderungModule.HelperId + ".seite";

    private readonly IHelperSettings _settings;
    private bool _alarm;

    public WasserfoerderungViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _settings = services.DeviceOnlySettings ?? new InMemoryHelperSettings();
        Einstellungen = new EinstellungenViewModel(_settings);
        var bestand = new Kartenbestand(services.Maps);
        var quelle = new Standortquelle(services.Location);
        Planen = new PlanenViewModel(Einstellungen, bestand, _settings, quelle, services.Time, services.SystemSettings, services.OpenMapPacks, services.FileSaver);
        Abfahren = new AbfahrenViewModel(Einstellungen, bestand, _settings, quelle, services.Time, services.Barometer, services.Alarm, services.Awake, services.SystemSettings, services.FileSaver);
        _seite = Enum.TryParse<WasserfoerderungSeite>(_settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite) ? seite : WasserfoerderungSeite.Planen;

        // Its button is on ABFAHREN, and it must not ring behind the other tab.
        Abfahren.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AbfahrenViewModel.AlarmTitel))
            {
                ZeigeAlarm();
            }
        };
        ZeigeAlarm();

        // The alarm is said at once, over anything still waiting: the pump is behind the vehicle already.
        services.ScreenReader.AnnounceChanges(Abfahren, nameof(AbfahrenViewModel.AlarmTitel), () => Abfahren.IsAlarm ? $"{Abfahren.AlarmTitel}, {Abfahren.AlarmText}" : null, atOnce: true);
        services.ScreenReader.AnnounceChanges(Abfahren, nameof(AbfahrenViewModel.Status), () => Abfahren.Sucht ? null : Abfahren.Status);
        services.ScreenReader.AnnounceChanges(Planen, nameof(PlanenViewModel.Status), () => Planen.IsKarte ? Planen.Status : null);
        services.ScreenReader.AnnounceChanges(Planen.Strecke, nameof(SchlauchstreckeViewModel.Ansage), () => Planen.Strecke.Ansage);

        // A question waits its moment: its answer gets the focus, and TalkBack naming that button would cut it off (#328).
        services.ScreenReader.AnnounceChanges(Abfahren, nameof(AbfahrenViewModel.Weglassfrage), () => Abfahren.Weglassfrage);
        services.ScreenReader.AnnounceChanges(Abfahren, nameof(AbfahrenViewModel.FragtLoeschen), () => Abfahren.FragtLoeschen ? AbfahrenViewModel.LoeschText : null);
        services.ScreenReader.AnnounceChanges(Planen, nameof(PlanenViewModel.FragtLoeschen), () => Planen.FragtLoeschen ? PlanenViewModel.LoeschText : null);
        foreach (var strecke in new[] { Planen.Strecke, Abfahren.Strecke })
        {
            services.ScreenReader.AnnounceChanges(strecke, nameof(SchlauchstreckeViewModel.Abstandsfrage), () => strecke.Abstandsfrage);
        }

        foreach (var gpx in new[] { Planen.Gpx, Abfahren.Gpx })
        {
            services.ScreenReader.AnnounceChanges(gpx, nameof(GpxAusgabe.Meldung), () => gpx.Meldung);
            services.ScreenReader.AnnounceChanges(gpx, nameof(GpxAusgabe.Fehler), () => gpx.Fehler);
        }
    }

    public EinstellungenViewModel Einstellungen { get; }

    public PlanenViewModel Planen { get; }

    public AbfahrenViewModel Abfahren { get; }

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => WasserfoerderungAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Seite.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPlanen))]
    [NotifyPropertyChangedFor(nameof(IsAbfahren))]
    [NotifyPropertyChangedFor(nameof(AktuelleSeite))]
    private WasserfoerderungSeite _seite;

    /// <summary>The resumption of a recording on coming to the page, for a test to await.</summary>
    public Task Betreten { get; private set; } = Task.CompletedTask;

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsPlanen
    {
        get => Seite == WasserfoerderungSeite.Planen;
        set => Zeige(value, WasserfoerderungSeite.Planen);
    }

    public bool IsAbfahren
    {
        get => Seite == WasserfoerderungSeite.Abfahren;
        set => Zeige(value, WasserfoerderungSeite.Abfahren);
    }

    public void Enter() => Betreten = Abfahren.BetreteAsync();

    public void Leave()
    {
        Planen.Verlasse();
        Abfahren.Verlasse();
    }

    public bool TryGoBack()
    {
        if (IsPlanen)
        {
            if (Planen.GeheZurueck())
            {
                return true;
            }

            if (!Abfahren.Laeuft)
            {
                return false;
            }

            // Leaving would pause the recording, and that is asked where the user sees it run.
            Seite = WasserfoerderungSeite.Abfahren;
        }

        return Abfahren.GeheZurueck();
    }

    private void ZeigeAlarm()
    {
        if (Abfahren.IsAlarm && !_alarm)
        {
            Seite = WasserfoerderungSeite.Abfahren;
        }

        _alarm = Abfahren.IsAlarm;
    }

    private void Zeige(bool isGewaehlt, WasserfoerderungSeite seite)
    {
        if (isGewaehlt)
        {
            Seite = seite;
        }
    }

    partial void OnSeiteChanged(WasserfoerderungSeite value)
    {
        _settings.Set(SeiteKey, value.ToString());
        if (value != WasserfoerderungSeite.Planen)
        {
            Planen.Verlasse();
        }
    }
}
