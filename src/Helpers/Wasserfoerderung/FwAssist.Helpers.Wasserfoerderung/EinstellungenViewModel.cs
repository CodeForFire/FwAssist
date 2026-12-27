using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Core;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// The choices both tabs calculate with, kept as they change. The Förderstrom offers only values the
/// source of the chosen hose has a friction for, so there is always something to calculate with.
/// </summary>
public sealed partial class EinstellungenViewModel : ObservableObject
{
    private const string Vorsilbe = WasserfoerderungModule.HelperId + ".";

    private readonly IHelperSettings _settings;
    private Schlauch _schlauch;
    private int _leitungen;
    private int _foerderstrom;
    private int _ausgangsdruck;

    public EinstellungenViewModel(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _schlauch = Foerdervorgaben.Von(Enum.TryParse<Schlauchart>(settings.Get(Vorsilbe + "schlauch"), out var art) ? art : Schlauchart.B);
        _leitungen = Math.Clamp(Lies("leitungen", 1), 1, Foerdervorgaben.HoechstensLeitungen);
        _ausgangsdruck = Lies("ausgangsdruck", (int)Foerdervorgaben.AusgangsdruckEn) == (int)Foerdervorgaben.AusgangsdruckDin
            ? (int)Foerdervorgaben.AusgangsdruckDin
            : (int)Foerdervorgaben.AusgangsdruckEn;
        _foerderstrom = Passend(Lies("foerderstrom", Foerdervorgaben.StandardFoerderstrom));
        Eingangsdruck = new NumberField(
            settings,
            new(Vorsilbe + "eingangsdruck", "Pumpeneingangsdruck mindestens, in bar", Foerdervorgaben.Eingangsdruck, 5m, "Von 1,5 bis 5 bar möglich.", Formatting.Number(Foerdervorgaben.Eingangsdruck, 1)),
            Geaendert);
        (_auftrag, _schlaeuche, _leitungszahlen, _foerderstroeme, _druecke) = Alles();
    }

    /// <summary>The choices as the planner takes them. An Eingangsdruck that is empty or wrong counts as 1.5 bar.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AbstandText))]
    [NotifyPropertyChangedFor(nameof(AbstandErklaerung))]
    [NotifyPropertyChangedFor(nameof(Hinweise))]
    [NotifyPropertyChangedFor(nameof(HasHinweise))]
    [NotifyPropertyChangedFor(nameof(Rechenweg))]
    private Foerderauftrag _auftrag;

    [ObservableProperty]
    private IReadOnlyList<Wahl> _schlaeuche;

    [ObservableProperty]
    private IReadOnlyList<Wahl> _leitungszahlen;

    [ObservableProperty]
    private IReadOnlyList<Wahl> _foerderstroeme;

    [ObservableProperty]
    private IReadOnlyList<Wahl> _druecke;

    /// <summary>The choices can be changed: not while a drive is recorded, whose pumps already stand.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGesperrt))]
    private bool _isFrei = true;

    public bool IsGesperrt => !IsFrei;

    public static string Richtwerte => Foerdervorgaben.Richtwerte;

    public NumberField Eingangsdruck { get; }

    /// <summary>"540 m", the spacing on the flat.</summary>
    public string AbstandText => Anzeige.Meter(Auftrag.AbstandInDerEbene);

    public string AbstandErklaerung =>
        $"{Anzeige.Zahl(Auftrag.Verfuegbar)} bar verfügbar, {Anzeige.Zahl(Auftrag.Reibung.BarJe100Meter)} bar Reibungsverlust je 100 m. Bergauf stehen die Pumpen enger.";

    public IReadOnlyList<string> Hinweise => Foerderhinweise.ZumAuftrag(Auftrag);

    public bool HasHinweise => Hinweise.Count > 0;

    public IReadOnlyList<string> Rechenweg => WasserfoerderungRechenweg.Zeilen(Auftrag, null);

    private (Foerderauftrag Auftrag, IReadOnlyList<Wahl> Schlaeuche, IReadOnlyList<Wahl> Leitungen, IReadOnlyList<Wahl> Stroeme, IReadOnlyList<Wahl> Druecke) Alles() => (
        new Foerderauftrag(_schlauch, _leitungen, _foerderstrom, _ausgangsdruck, Eingangsdruck.Value ?? Foerdervorgaben.Eingangsdruck),
        [.. Foerdervorgaben.Schlaeuche.Select(s => new Wahl((int)s.Art, s.Art.ToString(), $"{s.Nennweite} mm", $"{s.Art}-Schlauch, {s.Nennweite} Millimeter", s == _schlauch, () => Waehle(() => _schlauch = s)))],
        [.. Enumerable.Range(1, Foerdervorgaben.HoechstensLeitungen).Select(n => new Wahl(n, Formatting.Number(n), string.Empty, n == 1 ? "Eine Schlauchstrecke" : $"{n} parallele Schlauchstrecken", n == _leitungen, () => Waehle(() => _leitungen = n)))],
        [.. Foerdervorgaben.Foerderstroeme(_schlauch, _leitungen).Select(l => new Wahl(l, Formatting.Number(l), string.Empty, $"{Formatting.Number(l)} Liter pro Minute", l == _foerderstrom, () => Waehle(() => _foerderstrom = l)))],
        [Druck(Foerdervorgaben.AusgangsdruckEn, "EN 1028-1"), Druck(Foerdervorgaben.AusgangsdruckDin, "DIN 14420")]);

    private Wahl Druck(decimal bar, string norm) =>
        new((int)bar, $"{Anzeige.Zahl(bar)} bar", norm, $"{Anzeige.Zahl(bar)} bar, Pumpe nach {norm}", (int)bar == _ausgangsdruck, () => Waehle(() => _ausgangsdruck = (int)bar));

    private void Waehle(Action aendere)
    {
        if (!IsFrei)
        {
            return;
        }

        aendere();
        _foerderstrom = Passend(_foerderstrom);
        _settings.Set(
        [
            new(Vorsilbe + "schlauch", _schlauch.Art.ToString()),
            new(Vorsilbe + "leitungen", _leitungen.ToString(CultureInfo.InvariantCulture)),
            new(Vorsilbe + "foerderstrom", _foerderstrom.ToString(CultureInfo.InvariantCulture)),
            new(Vorsilbe + "ausgangsdruck", _ausgangsdruck.ToString(CultureInfo.InvariantCulture)),
        ]);
        Geaendert();
    }

    private void Geaendert()
    {
        var (auftrag, schlaeuche, leitungen, stroeme, druecke) = Alles();

        // Only a list that holds other values is built anew: the button just tapped stays the one
        // it was, with its focus.
        Schlaeuche = Folge(Schlaeuche, schlaeuche);
        Leitungszahlen = Folge(Leitungszahlen, leitungen);
        Foerderstroeme = Folge(Foerderstroeme, stroeme);
        Druecke = Folge(Druecke, druecke);
        Auftrag = auftrag;
    }

    private static IReadOnlyList<Wahl> Folge(IReadOnlyList<Wahl> bisher, IReadOnlyList<Wahl> neu)
    {
        if (!bisher.Select(w => w.Wert).SequenceEqual(neu.Select(w => w.Wert)))
        {
            return neu;
        }

        // The old one first: a RadioButton group unchecks it anyway, and so none is ever checked twice.
        foreach (var (alt, jetzt) in bisher.Zip(neu).OrderBy(p => p.Second.IsSelected))
        {
            alt.IsSelected = jetzt.IsSelected;
        }

        return bisher;
    }

    // The value itself when the hose has a friction for it, else the next higher one on offer, else the highest.
    private int Passend(int foerderstrom)
    {
        var angebot = Foerdervorgaben.Foerderstroeme(_schlauch, _leitungen);
        return angebot.FirstOrDefault(l => l >= foerderstrom, angebot[^1]);
    }

    private int Lies(string name, int sonst) =>
        int.TryParse(_settings.Get(Vorsilbe + name), NumberStyles.None, CultureInfo.InvariantCulture, out var wert) ? wert : sonst;
}
