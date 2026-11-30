using System.Globalization;
using System.Text.RegularExpressions;

namespace FwAssist.Helpers.Stoppuhr;

/// <summary>
/// The user's own Höchstzeit and Zeitmarken, as typed: every time as <c>m:ss</c>, the marks separated
/// by commas, each optionally followed by what is due then, e.g. <c>1:30 Wasser am Verteiler, 2:00</c>.
/// </summary>
public static partial class EigeneZeiten
{
    public const string Id = "eigene";

    public const string HoechstzeitError = "Als m:ss eintragen, z. B. 3:10.";

    public const string MarkeText = "Zeitmarke";

    /// <summary>The most marks a user can enter; more do not fit the field anyway.</summary>
    public const int MaxMarken = 20;

    /// <summary>
    /// Reads a Höchstzeit. Empty means none and is valid, with <paramref name="zeit"/>
    /// <see langword="null"/>; anything else must be a time from 0:01 to 99:59.
    /// </summary>
    public static bool TryParseHoechstzeit(string? text, out TimeSpan? zeit)
    {
        zeit = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!TryParseZeit(text.Trim(), out var parsed))
        {
            return false;
        }

        zeit = parsed;
        return true;
    }

    /// <summary>
    /// Reads the Zeitmarken, sorted by time. Empty means none. On failure <paramref name="error"/>
    /// names the first entry that is not a mark.
    /// </summary>
    public static bool TryParseMarken(string? text, out IReadOnlyList<Zeitmarke> marken, out string error)
    {
        marken = [];
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var entries = text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (entries.Length > MaxMarken)
        {
            error = $"Höchstens {MaxMarken} Zeitmarken.";
            return false;
        }

        var parsed = new List<Zeitmarke>(entries.Length);
        foreach (var entry in entries)
        {
            var parts = entry.Split(' ', 2);
            if (!TryParseZeit(parts[0], out var at))
            {
                error = $"„{entry}“ beginnt nicht mit einer Zeit. Als m:ss eintragen, durch Komma getrennt, z. B. 1:30 Wasser am Verteiler, 2:00.";
                return false;
            }

            var label = parts.Length < 2 ? string.Empty : parts[1].Trim().TrimStart('–', '-').Trim();
            parsed.Add(new Zeitmarke(at, label.Length == 0 ? MarkeText : label));
        }

        marken = [.. parsed.OrderBy(m => m.At)];
        return true;
    }

    /// <summary>The user's own times as a <see cref="Zeitvorgabe"/>.</summary>
    public static Zeitvorgabe Vorgabe(TimeSpan? hoechstzeit, IReadOnlyList<Zeitmarke> marken)
    {
        ArgumentNullException.ThrowIfNull(marken);
        return new Zeitvorgabe(Id, "EIGENE", "Eigene Zeitmarken", hoechstzeit, marken, string.Empty, string.Empty);
    }

    private static bool TryParseZeit(string text, out TimeSpan zeit)
    {
        zeit = TimeSpan.Zero;
        var match = ZeitPattern().Match(text);
        if (!match.Success)
        {
            return false;
        }

        zeit = new TimeSpan(
            0,
            int.Parse(match.Groups["m"].Value, NumberStyles.None, CultureInfo.InvariantCulture),
            int.Parse(match.Groups["s"].Value, NumberStyles.None, CultureInfo.InvariantCulture));
        return zeit > TimeSpan.Zero;
    }

    [GeneratedRegex(@"^(?<m>[0-9]{1,2}):(?<s>[0-5][0-9])$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex ZeitPattern();
}
