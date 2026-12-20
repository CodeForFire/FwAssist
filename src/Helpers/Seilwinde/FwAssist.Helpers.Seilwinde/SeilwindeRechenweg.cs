using FwAssist.Core;

namespace FwAssist.Helpers.Seilwinde;

/// <summary>
/// How the Seilwinde gets to its Richtwerte, one German line per step, for SO WIRD GERECHNET (#17,
/// #103). Before the Gewicht is typed, each line shows the rule; once it is, the user's own numbers
/// worked through. Every figure comes from <see cref="Seilwindevorgaben"/> and every result from
/// <see cref="SeilwindeRechner"/>, so the text cannot drift from the arithmetic.
/// </summary>
public static class SeilwindeRechenweg
{
    /// <summary>Why every result errs towards too much.</summary>
    public const string SichereSeite =
        "Zur sicheren Seite gerechnet: 10 kN je t statt 9,81, der Widerstand mit der vollen Gewichtskraft "
        + "auch am Hang, je Rolle 10 % Verlust, Kräfte aufgerundet, die Leistung des Geräts abgerundet. "
        + "Für die Tragfähigkeit umgekehrt 9,81 kN je t.";

    /// <summary>The Aufrichten rule is a Faustwert, and says where it stops holding.</summary>
    public const string AufrichtenGenauer =
        "Aufrichten ist ein Faustwert. Genauer: Gewichtskraft × Abstand Schwerpunkt–Kippkante ÷ Höhe des "
        + "Seils über der Kippkante. Bei Tankfahrzeugen kann das deutlich mehr als die Hälfte sein.";

    /// <summary>What an Umlenkrolle's Anschlagmittel carries, by the angle between the strands.</summary>
    public const string Umlenkrolle = Seilwindevorgaben.Umlenkrolle;

    private static readonly string Kn = Formatting.Number(Seilwindevorgaben.KilonewtonJeTonne, 0);

    private static readonly string TragfaehigkeitJeTonne = Wie(Seilwindevorgaben.TragfaehigkeitKilonewtonJeTonne);

    private static readonly Rundschlinge Groesste = Seilwindevorgaben.Rundschlingen[^1];

    private static readonly string Verlust =
        Formatting.Number((1m - Seilwindevorgaben.WirkungsgradJeRolle) * 100m, 0);

    /// <summary>
    /// The steps, in the order the results are shown. <paramref name="tonnen"/> is
    /// <see langword="null"/> before a valid Gewicht is typed, and then every line states its rule.
    /// <paramref name="grad"/> may be <see langword="null"/>, which counts as level ground, as in the
    /// result. Without <paramref name="nennzugkraft"/> the steps after the Zugkraft show their rule.
    /// </summary>
    public static IReadOnlyList<string> Zeilen(
        decimal? tonnen, Untergrundklasse untergrund, Lastart last, decimal? grad, decimal? nennzugkraft)
    {
        ArgumentNullException.ThrowIfNull(untergrund);
        if (tonnen is not { } t)
        {
            return
            [
                $"Gewichtskraft: Gewicht in t × {Kn} kN/t.",
                "Rollwiderstand, die Last rollt: Gewichtskraft × Faktor. "
                    + Faktoren(Lastart.Rollt),
                "Gleitwiderstand, die Last rutscht: " + Faktoren(Lastart.Rutscht),
                "Schlamm, ob die Last rollt oder rutscht: " + Schlamm(),
                "Neigung: Gewichtskraft × sin(Neigung). Der Widerstand rechnet mit der vollen Gewichtskraft.",
                "Benötigte Zugkraft: Widerstand + Neigung.",
                $"Lose Rollen: 1 lose Rolle 2 Stränge, 2 Rollen 3 Stränge, je Rolle {Verlust} % Verlust. "
                    + "Gerechnet wird mit so wenig Rollen wie möglich.",
                "Seilkraft am Gerät: benötigte Zugkraft ÷ (Stränge × verbleibende Kraft).",
                RundschlingenRegel(),
                Umlenkrolle,
                "Aufrichten aus der Seitenlage: halbe Gewichtskraft. " + AufrichtenGenauer,
                SichereSeite,
            ];
        }

        var gewichtskraft = SeilwindeRechner.Gewichtskraft(t);
        var faktor = untergrund.Faktor(last);
        var widerstand = SeilwindeRechner.Widerstand(gewichtskraft, faktor);
        var neigungGrad = grad ?? 0m;
        var neigung = SeilwindeRechner.Neigung(gewichtskraft, neigungGrad);
        var zugkraft = widerstand + neigung;
        var g = Kraft(gewichtskraft);
        List<string> zeilen =
        [
            $"Gewichtskraft: {Wie(t)} t × {Kn} kN/t = {g}.",
            $"{(last == Lastart.Rollt ? "Rollwiderstand" : "Gleitwiderstand")}: {g} × {Wie(faktor)} "
                + $"({untergrund.Name}) = {Kraft(widerstand)}.",
            $"Neigung: {g} × sin({Wie(neigungGrad)}°) = {Kraft(neigung)}.",
            $"Benötigte Zugkraft: {Kraft(widerstand)} + {Kraft(neigung)} = {Kraft(zugkraft)}.",
        ];

        if (nennzugkraft is { } nenn)
        {
            var e = SeilwindeRechner.Rechne(t, untergrund, last, neigungGrad, nenn);
            zeilen.AddRange(Umlenken(e));
            zeilen.AddRange(Rundschlingen(grad, Kraefte(e)));
        }
        else
        {
            zeilen.Add($"Lose Rollen: so wenig wie möglich, je Rolle {Verlust} % Verlust.");
            zeilen.AddRange(Rundschlingen(grad, [zugkraft]));
        }

        zeilen.Add(Umlenkrolle);
        zeilen.Add($"Aufrichten aus der Seitenlage: {g} ÷ 2 = {Kraft(SeilwindeRechner.Aufrichten(gewichtskraft))}. "
            + AufrichtenGenauer);
        zeilen.Add(SichereSeite);
        return zeilen;
    }

    /// <summary>
    /// The smallest Rundschlinge for <paramref name="kilonewton"/>, worked through: "Rundschlinge für
    /// 16,6 kN: 16,6 kN ÷ 9,81 kN/t = 1,7 t. Direkt grün 2 t × 1 = 2 t, …".
    /// </summary>
    public static string Rundschlinge(decimal kilonewton)
    {
        var tonnen = SeilwindeRechner.Tragfaehigkeit(kilonewton);
        var wahlen = SeilwindeRechner.Rundschlingen(tonnen).Select(w => w.Schlinge is { } s
            ? $"{w.Art.Name} {s.Name} {Wie(s.Tonnen)} t × {Wie(w.Art.Lastfaktor)} = {Tonnen(s.Tonnen * w.Art.Lastfaktor)}"
            : $"{w.Art.Name} keine, {Groesste.Name} {Wie(Groesste.Tonnen)} t × {Wie(w.Art.Lastfaktor)} = "
                + $"{Tonnen(Groesste.Tonnen * w.Art.Lastfaktor)} reicht nicht");
        return $"Rundschlinge für {Kraft(kilonewton)}: {Kraft(kilonewton)} ÷ {TragfaehigkeitJeTonne} kN/t = {Tonnen(tonnen)}. "
            + Gross(string.Join(", ", wahlen)) + ".";
    }

    /// <summary>A Tragfähigkeit as the screen shows it: "1,7 t".</summary>
    public static string Tonnen(decimal tonnen) => $"{Formatting.Number(tonnen, 1)} t";

    /// <summary>A force as the screen shows it: "16,6 kN".</summary>
    public static string Kraft(decimal kilonewton) => $"{Formatting.Number(kilonewton, 1)} kN";

    /// <summary>A number with as many decimals as it was typed with: "16", "1,5".</summary>
    public static string Wie(decimal value) => Formatting.Number(value, value.Scale);

    private static IEnumerable<string> Umlenken(Seilwindeergebnis e)
    {
        var nenn = Wie(e.Nennzugkraft);
        var direkt = $"Direkt: {nenn} kN";
        var lose = $"Mit 1 loser Rolle: {nenn} kN × {Strangfaktor(2)} = {Kraft(e.Leistungen[1])}";
        var zwei = $"Mit 2 Rollen: {nenn} kN × {Strangfaktor(3)} = {Kraft(e.Leistungen[2])}";
        switch (e.Umlenkung)
        {
            case Umlenkung.Direkt:
                yield return $"{direkt}, reicht.";
                break;
            case Umlenkung.LoseRolle:
                yield return $"{direkt}, zu wenig. {lose}, reicht.";
                break;
            case Umlenkung.ZweiRollen:
                yield return $"{direkt}, zu wenig. {lose}, zu wenig, es fehlen {Kraft(e.Fehlt)}. {zwei}, reicht.";
                break;
            default:
                yield return $"{direkt}, zu wenig. {lose}, zu wenig. {zwei}, zu wenig, es fehlen {Kraft(e.Fehlt)}.";
                break;
        }

        if (e.Seilkraft is { } s)
        {
            var uebersetzung = e.Straenge switch
            {
                1 => "1",
                _ => $"({Strangfaktor(e.Straenge)})",
            };
            yield return $"Seilkraft am Gerät: {Kraft(e.Zugkraft)} ÷ {uebersetzung} = {Kraft(s)}.";
            if (e.Straenge == 3)
            {
                yield return $"Feste Rolle: 2 Stränge × {Kraft(s)} = {Kraft(2m * s)}.";
            }
        }
    }

    // A Rundschlinge is named only for the case the screen shows: a Neigung that was typed and
    // refused leaves the result empty, so it must not be read as level ground here.
    private static IEnumerable<string> Rundschlingen(decimal? grad, IEnumerable<decimal> kraefte) =>
        grad is null ? [] : kraefte.Distinct().Select(Rundschlinge).Append(Seilwindevorgaben.UFoermigHinweis);

    /// <summary>The forces an Anschlagmittel carries, in the order of the result: Last, Festpunkt, Gerät.</summary>
    private static IEnumerable<decimal> Kraefte(Seilwindeergebnis e)
    {
        yield return e.Zugkraft;
        if (e.Festpunkt is { } festpunkt)
        {
            yield return festpunkt;
        }

        if (e.Seilkraft is { } s)
        {
            yield return s;
        }
    }

    private static string RundschlingenRegel() =>
        $"Rundschlinge: Kraft ÷ {TragfaehigkeitJeTonne} kN/t, dann die kleinste, die das trägt, "
        + string.Join(", ", Seilwindevorgaben.Anschlagarten.Select(a => $"{a.Name} × {Wie(a.Lastfaktor)}")) + ". "
        + Gross(string.Join(", ", Seilwindevorgaben.Rundschlingen.Select(r => $"{r.Name} {Wie(r.Tonnen)} t"))) + ". "
        + Seilwindevorgaben.UFoermigHinweis;

    private static string Gross(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>The strands and what is left of each after the Rollen: "2 × 90 %", "3 × 81 %".</summary>
    private static string Strangfaktor(int straenge) =>
        $"{straenge} × {Formatting.Number(SeilwindeRechner.Uebersetzung(straenge) / straenge * 100m, 0)} %";

    private static string Faktoren(Lastart last) =>
        string.Join(", ", Seilwindevorgaben.Untergruende.Where(u => !u.IsSchlamm).Select(u => $"{u.Name} {Wie(u.Faktor(last))}"))
        + ".";

    private static string Schlamm() =>
        string.Join(", ", Seilwindevorgaben.Untergruende.Where(u => u.IsSchlamm).Select(u => $"{u.Untertitel} {Wie(u.Rollt)}"))
        + ".";
}
