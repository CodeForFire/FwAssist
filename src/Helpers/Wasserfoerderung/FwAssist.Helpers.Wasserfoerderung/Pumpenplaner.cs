namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// Places the pumps of a Schaltreihe that is closed up to the last one ([1] of <see cref="Foerdervorgaben"/>, sections
/// 2.2 to 2.4): the next one stands at the last whole metre up to which friction and height have
/// nowhere used up more than the available pressure. Looking at every metre is what finds a hilltop
/// in the middle of a section, where the pressure is lower than at its end. The last hose may end in
/// an open Behälter, which needs less pressure than a pump (#304).
/// </summary>
public static class Pumpenplaner
{
    /// <summary>
    /// The plan for <paramref name="profil"/>. The first Verstärkerpumpen stand at
    /// <paramref name="gesetzt"/>, in metres from the Wasserentnahme and rising, where the user put
    /// them; the ones after are calculated. While the route is still being driven it is
    /// <paramref name="offen"/>, and a pump at its end counts although no hose has left it yet.
    /// </summary>
    public static Pumpenplan Plane(Foerderauftrag auftrag, Hoehenprofil profil, IReadOnlyList<int>? gesetzt = null, bool offen = false)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        ArgumentNullException.ThrowIfNull(profil);
        var abschnitte = new List<Abschnitt>();
        var von = 0;
        foreach (var pumpe in (gesetzt ?? []).Where(p => p > 0 && (p < profil.Laenge || (offen && p == profil.Laenge))).Distinct().Order())
        {
            abschnitte.Add(Miss(auftrag, profil, abschnitte.Count + 1, von, pumpe));
            von = pumpe;
        }

        if (offen && von == profil.Laenge)
        {
            abschnitte.Add(Miss(auftrag, profil, abschnitte.Count + 1, von, von));
        }

        while (von < profil.Laenge)
        {
            // While it is still being driven, nobody knows yet which pump is the last one.
            var bis = !offen && ReichtZurAbgabe(auftrag, profil, von) ? profil.Laenge : ReichtBis(auftrag, profil, von);
            if (bis == von)
            {
                // What is left is shown as one section, so the list still adds up to the whole route.
                abschnitte.Add(Miss(auftrag, profil, abschnitte.Count + 1, von, profil.Laenge));
                return new Pumpenplan(auftrag, profil, abschnitte, von);
            }

            abschnitte.Add(Miss(auftrag, profil, abschnitte.Count + 1, von, bis));
            von = bis;
        }

        return new Pumpenplan(auftrag, profil, abschnitte, null);
    }

    /// <summary>
    /// How far a pump at <paramref name="von"/> reaches, in metres from the Wasserentnahme: the last
    /// one up to which the Eingangsdruck holds everywhere, or the end of the route.
    /// </summary>
    public static int ReichtBis(Foerderauftrag auftrag, Hoehenprofil profil, int von)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        ArgumentNullException.ThrowIfNull(profil);
        for (var m = von + 1; m <= profil.Laenge; m++)
        {
            if (DruckBei(auftrag, profil, von, m) < auftrag.Eingangsdruck)
            {
                return m - 1;
            }
        }

        return profil.Laenge;
    }

    /// <summary>
    /// Whether a pump at <paramref name="von"/> is the last one: its hose reaches the Wasserabgabe.
    /// Into an open Behälter the Restdruck is enough at the end. On the way the pressure may only
    /// fall below the Eingangsdruck if it is nowhere lower than at the end: a hilltop needs all of it.
    /// </summary>
    public static bool ReichtZurAbgabe(Foerderauftrag auftrag, Hoehenprofil profil, int von)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        ArgumentNullException.ThrowIfNull(profil);
        var ende = DruckBei(auftrag, profil, von, profil.Laenge);
        var unterwegs = Math.Min(auftrag.Eingangsdruck, ende);
        return ende >= (auftrag.Restdruck ?? auftrag.Eingangsdruck)
            && Enumerable.Range(von, profil.Laenge - von).All(m => DruckBei(auftrag, profil, von, m) >= unterwegs);
    }

    /// <summary>The pressure at <paramref name="bei"/> in the hose from a pump at <paramref name="von"/>, in bar.</summary>
    public static decimal DruckBei(Foerderauftrag auftrag, Hoehenprofil profil, int von, int bei)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        ArgumentNullException.ThrowIfNull(profil);
        return auftrag.Ausgangsdruck
            - auftrag.ReibungAuf(bei - von)
            - (profil.Unterschied(von, bei) / Foerdervorgaben.MeterJeBar);
    }

    /// <summary>The section from <paramref name="von"/> to <paramref name="bis"/>, worked through.</summary>
    private static Abschnitt Miss(Foerderauftrag auftrag, Hoehenprofil profil, int nummer, int von, int bis)
    {
        var (niedrigster, niedrigsterBei) = (auftrag.Ausgangsdruck, von);
        var hoechster = auftrag.Ausgangsdruck;
        var ruhe = auftrag.Ausgangsdruck;
        for (var m = von + 1; m <= bis; m++)
        {
            var druck = DruckBei(auftrag, profil, von, m);
            hoechster = Math.Max(hoechster, druck);
            ruhe = Math.Max(ruhe, auftrag.Ausgangsdruck - (profil.Unterschied(von, m) / Foerdervorgaben.MeterJeBar));
            if (druck <= niedrigster)
            {
                (niedrigster, niedrigsterBei) = (druck, m);
            }
        }

        return new Abschnitt(
            nummer,
            von,
            bis,
            profil.Unterschied(von, bis),
            auftrag.ReibungAuf(bis - von),
            DruckBei(auftrag, profil, von, bis),
            niedrigster,
            niedrigsterBei,
            hoechster,
            ruhe,
            Pumpenplan.Aufgerundet(bis - von, auftrag.Schlauch.LaengeMeter) * auftrag.Leitungen);
    }
}
