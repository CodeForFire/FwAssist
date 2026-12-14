using System.Globalization;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// The one place that names a Wehr on screen. Two Wehren may share a folder name ("Einsatzunterlagen"
/// on one Gemeinde server), so a name used more than once gets " · server", and one still not unique
/// gets " (2)", " (3)" in id order. Names compare ignoring case, as the list sorts them.
/// </summary>
public static class ShelfNames
{
    /// <summary>The shown name of every Wehr in <paramref name="wehren"/>, by id; every value is distinct.</summary>
    public static IReadOnlyDictionary<string, string> Of(IReadOnlyList<ShelfWehr> wehren)
    {
        ArgumentNullException.ThrowIfNull(wehren);
        var ordered = wehren.OrderBy(w => w.Id, StringComparer.Ordinal).ToList();
        var shared = ordered
            .GroupBy(w => w.Index.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // The server only, never the link: the link holds the share's secret token.
        var candidates = ordered.ToDictionary(
            w => w.Id,
            w => shared.Contains(w.Index.Name) && NextcloudShareLink.TryParse(w.Index.Link, out var link)
                ? $"{w.Index.Name} · {link.Host}"
                : w.Index.Name,
            StringComparer.Ordinal);

        var taken = candidates.Values.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var w in ordered)
        {
            var name = candidates[w.Id];
            if (!seen.Add(name))
            {
                var n = 2;
                while (taken.Contains(Numbered(name, n)))
                {
                    n++;
                }

                name = Numbered(name, n);
                taken.Add(name);
            }

            names[w.Id] = name;
        }

        return names;
    }

    private static string Numbered(string name, int n) => string.Create(CultureInfo.InvariantCulture, $"{name} ({n})");
}
