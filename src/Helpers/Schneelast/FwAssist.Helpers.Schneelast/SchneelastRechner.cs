namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// The load of the snow on a roof, from samples cut out with a pipe and weighed (#18). The formula,
/// the correction for the pitch and the weight of ice are those of the Bavarian Merkblatt "Der
/// nächste Winter kommt bestimmt" (November 2012), pages 3 and 4.
/// <para>
/// Rounding errs towards more load: the pipe's opening rounds down, everything after it up. Each
/// step starts from the rounded result of the one before, so every figure on screen can be worked
/// through by hand (#103).
/// </para>
/// </summary>
public static class SchneelastRechner
{
    /// <summary>Ice that was not weighed with a sample: 9 kg/m² for each centimetre (Bavarian Merkblatt, page 3).</summary>
    public const decimal EisJeCm = 9m;

    /// <summary>100 kg on a square metre count as 1 kN/m² (Bavarian Merkblatt, page 2).</summary>
    public const decimal KgJeKilonewton = 100m;

    /// <summary>The steepest pitch the Merkblatt's table corrects for.</summary>
    public const decimal MaxNeigung = 60m;

    /// <summary>How many samples the page asks for: the Merkblatt Schnee (Baden-Württemberg, 4.2) takes the mean of three.</summary>
    public const int EmpfohleneProben = 3;

    /// <summary>Square centimetres in a square metre: the pipe is measured in cm, the load is per m².</summary>
    public const decimal QcmJeQm = 10000m;

    /// <summary>Kilograms in a tonne.</summary>
    public const decimal KgJeTonne = 1000m;

    /// <summary>The whole, in per cent.</summary>
    public const decimal Ganzes = 100m;

    private const decimal Pi = 3.14159265358979m;

    private const decimal Ganz = 1m;

    private const decimal Zehntel = 0.1m;

    private const decimal Hundertstel = 0.01m;

    private const decimal Tausendstel = 0.001m;

    // The cosine is a double: that of 60° is a hair beside a half, and rounding up would turn the
    // factor 2 into 2,01. Nine places are far finer than anything shown and far coarser than that.
    private const int KosinusStellen = 9;

    /// <summary>The pipe's opening, π × d² / 4, in cm², rounded down to a tenth.</summary>
    public static decimal OeffnungQcm(decimal durchmesserCm) =>
        Math.Floor(Pi * durchmesserCm * durchmesserCm / 4m / Zehntel) * Zehntel;

    /// <summary>The mean weight of the samples, rounded up to the gram.</summary>
    public static decimal MittelKg(IReadOnlyList<decimal> probenKg)
    {
        ArgumentNullException.ThrowIfNull(probenKg);
        return Auf(probenKg.Sum() / probenKg.Count, Tausendstel);
    }

    /// <summary>The snow on a square metre of the roof's surface, in whole kg.</summary>
    public static decimal JeDachflaeche(decimal probeKg, decimal oeffnungQcm) => Auf(probeKg * QcmJeQm / oeffnungQcm, Ganz);

    /// <summary>The ice on a square metre of the roof's surface, in whole kg.</summary>
    public static decimal EisLast(decimal eisCm) => Auf(eisCm * EisJeCm, Ganz);

    /// <summary>
    /// What turns a load per m² of a pitched roof into one per m² of its Grundriss: 1 / cos of the
    /// pitch, rounded up to two places. That is the Merkblatt's table at each of its angles. It
    /// holds for a sample taken at right angles to the roof.
    /// </summary>
    public static decimal Neigungsfaktor(decimal neigungGrad)
    {
        var kosinus = Math.Round((decimal)Math.Cos((double)neigungGrad * Math.PI / 180.0), KosinusStellen);
        return Auf(1m / kosinus, Hundertstel);
    }

    /// <summary>The load on a square metre of the Grundriss, in whole kg.</summary>
    public static decimal JeGrundriss(decimal jeDachflaeche, decimal faktor) => Auf(jeDachflaeche * faktor, Ganz);

    /// <summary>A load in kN/m². Exact: a whole number of kg has two decimals here.</summary>
    public static decimal Kilonewton(decimal kgJeQm) => kgJeQm / KgJeKilonewton;

    /// <summary>The load on the whole roof, in whole kg.</summary>
    public static decimal GesamtKg(decimal kgJeQm, decimal grundflaecheQm) => Auf(kgJeQm * grundflaecheQm, Ganz);

    /// <summary>The same in tonnes, rounded up to a tenth.</summary>
    public static decimal Tonnen(decimal kg) => Auf(kg / KgJeTonne, Zehntel);

    /// <summary>The share of the Schneelast in the building's Statik, in whole per cent.</summary>
    public static decimal AnteilProzent(decimal kilonewton, decimal statikKilonewton) =>
        Auf(kilonewton * Ganzes / statikKilonewton, Ganz);

    /// <summary>One sample's way to the load per m² of the Grundriss.</summary>
    public static Dachlast Last(decimal probeKg, decimal oeffnungQcm, decimal eisCm, decimal faktor)
    {
        var schnee = JeDachflaeche(probeKg, oeffnungQcm);
        var mitEis = schnee + EisLast(eisCm);
        return new(probeKg, schnee, mitEis, JeGrundriss(mitEis, faktor));
    }

    /// <summary>
    /// The whole calculation: the mean of the samples, and the heaviest one beside it, because a
    /// mean hides a Verwehung.
    /// </summary>
    public static SchneelastErgebnis Rechne(IReadOnlyList<decimal> probenKg, decimal durchmesserCm, decimal eisCm, decimal neigungGrad)
    {
        ArgumentNullException.ThrowIfNull(probenKg);
        var oeffnung = OeffnungQcm(durchmesserCm);
        var faktor = Neigungsfaktor(neigungGrad);
        return new(
            oeffnung,
            faktor,
            Last(MittelKg(probenKg), oeffnung, eisCm, faktor),
            Last(Auf(probenKg.Max(), Tausendstel), oeffnung, eisCm, faktor));
    }

    private static decimal Auf(decimal value, decimal schritt) => Math.Ceiling(value / schritt) * schritt;
}
