namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>Where the pumps of a Schlauchstrecke stand and what it takes to lay it; see <see cref="Pumpenplaner"/>.</summary>
/// <param name="Auftrag">What it was calculated for.</param>
/// <param name="Profil">The route's length and heights.</param>
/// <param name="Abschnitte">One section per pump, in order; empty for a route of no length.</param>
/// <param name="ZuSteilAb">
/// Where the route rises so steeply that no next pump can be placed, in metres; null when the plan
/// reaches the Wasserabgabe.
/// </param>
public sealed record Pumpenplan(Foerderauftrag Auftrag, Hoehenprofil Profil, IReadOnlyList<Abschnitt> Abschnitte, int? ZuSteilAb)
{
    public int Laenge => Profil.Laenge;

    /// <summary>Every pump, the one at the Wasserentnahme included.</summary>
    public int Pumpen => Abschnitte.Count;

    /// <summary>Whether the hose of <paramref name="abschnitt"/> ends in an open Behälter and not at a pump.</summary>
    public bool EndetImBehaelter(Abschnitt abschnitt)
    {
        ArgumentNullException.ThrowIfNull(abschnitt);
        return Auftrag.IsBehaelter && abschnitt.Nummer == Pumpen;
    }

    public int Verstaerkerpumpen => Math.Max(Pumpen - 1, 0);

    /// <summary>Where the pumps stand, the one at the Wasserentnahme at 0 first.</summary>
    public IReadOnlyList<int> Standorte => [.. Abschnitte.Select(a => a.Von)];

    /// <summary>The Schläuche for all lines.</summary>
    public int Schlaeuche => Abschnitte.Sum(a => a.Schlaeuche);

    /// <summary>One for every three pumps, begun threes counted ([1], section 3.4).</summary>
    public int Reservepumpen => Aufgerundet(Pumpen, Foerdervorgaben.PumpenJeReservepumpe);

    /// <summary>Two per pump and line ([1], section 3.4).</summary>
    public int Reserveschlaeuche => Pumpen * Foerdervorgaben.ReserveschlaeucheJePumpe * Auftrag.Leitungen;

    /// <summary>The water in all lines once the route is full, in litres, rounded up.</summary>
    public int Fuellmenge => (int)Math.Ceiling(Laenge * Auftrag.Schlauch.LiterJeMeter * Auftrag.Leitungen);

    /// <summary>
    /// How long filling the route takes at least, in full minutes. Raising the pressure slowly takes
    /// longer ([1], section 3.8), and a hose widens under pressure.
    /// </summary>
    public int Fuellminuten => Aufgerundet(Fuellmenge, Auftrag.Foerderstrom);

    /// <summary><paramref name="menge"/> ÷ <paramref name="je"/>, a begun one counted whole.</summary>
    internal static int Aufgerundet(int menge, int je) => (menge + je - 1) / je;
}
