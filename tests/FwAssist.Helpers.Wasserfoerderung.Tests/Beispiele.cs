namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>Routes and settings the tests calculate with.</summary>
internal static class Beispiele
{
    // The worked example in the Lernbar's form "Vermessen einer Förderstrecke"
    // (feuerwehr-lernbar.bayern/api/media/133): each station's distance and height, in metres.
    public static readonly (double Meter, double? Hoehe)[] Formular =
    [
        (0, 320), (200, 330), (300, 338), (350, 343), (500, 366), (600, 377),
        (900, 399), (920, 403), (1100, 438), (1120, 441), (1350, 452),
    ];

    public static Foerderauftrag Auftrag(Schlauch? schlauch = null, int leitungen = 1, int foerderstrom = 800, decimal ausgangsdruck = 8m) =>
        new(schlauch ?? Foerdervorgaben.B, leitungen, foerderstrom, ausgangsdruck, Foerdervorgaben.Eingangsdruck);

    public static Hoehenprofil Eben(double meter) => Hoehenprofil.Durch([(0, 500), (meter, 500)]);
}
