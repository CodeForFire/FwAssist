using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Location;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// Turns the position on for a tab, and says in German what stands in the way: the permission, with
/// what it is for before Android asks a second time, or location switched off.
/// </summary>
public sealed partial class Standortzugang : ObservableObject
{
    public const string VerweigertText = "Ohne Standortfreigabe geht das nicht. Freigabe in den Einstellungen des Telefons erteilen.";

    public const string AusText = "Standort ist ausgeschaltet. In den Einstellungen des Telefons einschalten.";

    public const string UngefaehrText = "Nur der ungefähre Standort ist freigegeben. Genauen Standort in den Einstellungen des Telefons erlauben.";

    public const string FehlerText = "Die Einstellungen des Telefons ließen sich nicht öffnen.";

    private readonly Standortquelle _quelle;
    private readonly ISystemSettings? _android;
    private readonly string _erklaerung;
    private readonly Func<Task> _nochmal;
    private Func<bool?>? _oeffne;
    private bool _erklaert;

    /// <param name="quelle">The position source.</param>
    /// <param name="android">Android's settings pages.</param>
    /// <param name="erklaerung">What the position is for, said before the permission is asked for again.</param>
    /// <param name="nochmal">What STANDORT FREIGEBEN tries again.</param>
    public Standortzugang(Standortquelle quelle, ISystemSettings? android, string erklaerung, Func<Task> nochmal)
    {
        _quelle = quelle;
        _android = android;
        _erklaerung = erklaerung;
        _nochmal = nochmal;
    }

    /// <summary>What stands in the way; null for nothing.</summary>
    [ObservableProperty]
    private string? _meldung;

    /// <summary>The button that does something about it; null for none.</summary>
    [ObservableProperty]
    private string? _aktion;

    /// <summary>Starts the fixes for <paramref name="nutzer"/>; false, and <see cref="Meldung"/> says why, when none will come.</summary>
    public async Task<bool> StarteAsync(object nutzer)
    {
        ArgumentNullException.ThrowIfNull(nutzer);
        Verwerfe();
        if (!_erklaert && _quelle.BrauchtErklaerung)
        {
            Sage(_erklaerung, "STANDORT FREIGEBEN", null);
            return false;
        }

        _erklaert = false;
        var zugang = await _quelle.StarteAsync(nutzer);
        if (zugang == LocationAccess.Granted && _quelle.IsUngefaehr)
        {
            _quelle.Beende(nutzer);
            Sage(UngefaehrText, "ANDROID-EINSTELLUNGEN", () => _android?.OpenAppSettings());
            return false;
        }

        switch (zugang)
        {
            case LocationAccess.Granted:
                return true;
            case LocationAccess.Denied:
                Sage(VerweigertText, "ANDROID-EINSTELLUNGEN", () => _android?.OpenAppSettings());
                return false;
            default:
                Sage(AusText, "STANDORT EINSCHALTEN", () => _android?.OpenLocationSettings());
                return false;
        }
    }

    public void Verwerfe()
    {
        Aktion = null;
        Meldung = null;
    }

    [RelayCommand]
    private async Task Handle()
    {
        if (_oeffne is { } oeffne)
        {
            if (oeffne() == false)
            {
                Meldung = FehlerText;
            }

            return;
        }

        _erklaert = true;
        await _nochmal();
    }

    // The button before the text: whoever hears the text change finds the button already there.
    private void Sage(string text, string aktion, Func<bool?>? oeffne)
    {
        _oeffne = oeffne;
        Aktion = oeffne is null || _android is not null ? aktion : null;
        Meldung = text;
    }
}
