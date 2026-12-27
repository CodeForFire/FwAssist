using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// GPX SPEICHERN (#314) for the route of one tab. The route is Einsatz data that otherwise stays in
/// the app, so it leaves only on this tap, and the page says before what the file holds.
/// </summary>
public sealed partial class GpxAusgabe : ObservableObject
{
    public const string ErklaerungText =
        "Die Datei enthält den Weg der Schlauchstrecke und die Standorte der Pumpen. Sie liegt dann außerhalb der App, je nach Ordner auch in einer Cloud. Löschst du die Strecke in der App, bleibt die Datei bestehen.";

    public const string GespeichertText = "GPX-Datei gespeichert.";

    private readonly SchlauchstreckeViewModel _strecke;
    private readonly IFileSaver? _speicher;
    private readonly string _art;
    private readonly Func<bool> _mitHoehen;

    /// <param name="strecke">The route.</param>
    /// <param name="speicher">Android's save dialog; null offers no saving.</param>
    /// <param name="art">"geplant" or "aufgezeichnet", for the names of the track and the file.</param>
    /// <param name="mitHoehen">Whether the route's heights are above sea level.</param>
    public GpxAusgabe(SchlauchstreckeViewModel strecke, IFileSaver? speicher, string art, Func<bool> mitHoehen)
    {
        ArgumentNullException.ThrowIfNull(strecke);
        _strecke = strecke;
        _speicher = speicher;
        _art = art;
        _mitHoehen = mitHoehen;
        strecke.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SchlauchstreckeViewModel.Plan))
            {
                // What was saved is not this route any more.
                Verwerfe();
                OnPropertyChanged(nameof(IsAngeboten));
                SpeichernCommand.NotifyCanExecuteChanged();
            }
        };
    }

    public static string Erklaerung => ErklaerungText;

    /// <summary>There is a route, and it is not still being driven.</summary>
    public bool IsAngeboten => _speicher is not null && _strecke is { HasPlan: true, IsOffen: false };

    /// <summary>That the file was saved; null for nothing to say.</summary>
    [ObservableProperty]
    private string? _meldung;

    /// <summary>Why the file was not saved, in German; null when nothing failed.</summary>
    [ObservableProperty]
    private string? _fehler;

    /// <summary>Takes back what the last saving said.</summary>
    public void Verwerfe()
    {
        Meldung = null;
        Fehler = null;
    }

    [RelayCommand(CanExecute = nameof(IsAngeboten))]
    private async Task Speichern()
    {
        Verwerfe();
        if (_speicher is null || _strecke is not { Strecke: { } strecke, Plan: { } plan })
        {
            return;
        }

        try
        {
            var datei = GpxDatei.Schreibe($"Schlauchstrecke {_art}", strecke, plan, _mitHoehen());
            Meldung = await _speicher.SaveAsync($"schlauchstrecke-{_art}.gpx", datei) ? GespeichertText : null;
        }
        catch (FileSaveException e)
        {
            Fehler = e.Message;
        }
    }
}
