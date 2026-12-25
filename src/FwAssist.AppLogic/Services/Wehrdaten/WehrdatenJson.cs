using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using FwAssist.Core;

namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>
/// The envelope every kind of Wehrdaten shares, and the rules for its text. A file comes from the
/// Wehr's own server and is hostile input: it is read with one fixed set of options, a duplicate key
/// fails it, and every message names the file and the place, because the person who reads it is the
/// Kommandant or Gerätewart who wrote the file by hand.
/// </summary>
internal static class WehrdatenJson
{
    /// <summary>Deeper than any kind needs; a file nested further is no Wehrdaten.</summary>
    internal const int MaxDepth = 8;

    /// <summary>
    /// The one set of options for every kind. Comments and trailing commas are allowed because people
    /// edit these files by hand; neither changes what the data says.
    /// </summary>
    internal static readonly JsonDocumentOptions Options = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
        MaxDepth = MaxDepth,
    };

    private static ReadOnlySpan<byte> Utf8Bom => [0xEF, 0xBB, 0xBF];

    /// <summary>Reads the entries of one kind's list; false with a message that says where it failed.</summary>
    internal delegate bool EntriesReader<T>(JsonElement entries, DateOnly stand, [MaybeNullWhen(false)] out T value, [MaybeNullWhen(true)] out string error);

    /// <summary>
    /// Checks the envelope of <paramref name="json"/> (<c>format</c>, <c>version</c>, <c>stand</c>,
    /// <c>eintraege</c>) and hands the entries to <paramref name="read"/>. The file is taken whole or
    /// not at all.
    /// </summary>
    internal static bool TryRead<T>(ReadOnlyMemory<byte> json, WehrdatenArt art, EntriesReader<T> read, [MaybeNullWhen(false)] out T value, [MaybeNullWhen(true)] out string error)
    {
        value = default;
        var file = art.FileName;
        if (json.Length > art.MaxBytes)
        {
            error = TooBig(art);
            return false;
        }

        // Notepad and Excel save UTF-8 with a byte order mark, which JsonDocument does not skip.
        if (json.Span.StartsWith(Utf8Bom))
        {
            json = json[Utf8Bom.Length..];
        }

        try
        {
            using var doc = JsonDocument.Parse(json, Options);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = $"{file}: Die Datei muss mit {{ beginnen.";
                return false;
            }

            if (FindDuplicateKey(root) is { } key)
            {
                error = $"{file}: „{Shown(key)}“ steht zweimal im selben Abschnitt.";
                return false;
            }

            if (!root.TryGetProperty("format", out var format) || format.ValueKind != JsonValueKind.String ||
                !string.Equals(format.GetString(), art.Format, StringComparison.Ordinal))
            {
                error = $"{file}: „format“ muss „{art.Format}“ sein.";
                return false;
            }

            if (!root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out var number) || number < 1)
            {
                error = $"{file}: „version“ muss eine ganze Zahl ab 1 sein.";
                return false;
            }

            if (number > art.MaxVersion)
            {
                error = $"Für die {art.Label} dieser Wehr ist eine neuere FwAssist-Version nötig.";
                return false;
            }

            if (!root.TryGetProperty("stand", out var standText) || standText.ValueKind != JsonValueKind.String ||
                !DateOnly.TryParseExact(standText.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var stand))
            {
                error = $"{file}: „stand“ muss ein Datum wie „2026-12-01“ sein.";
                return false;
            }

            if (!root.TryGetProperty("eintraege", out var entries) || entries.ValueKind != JsonValueKind.Array)
            {
                error = $"{file}: „eintraege“ fehlt oder ist keine Liste [ … ].";
                return false;
            }

            return read(entries, stand, out value, out error);
        }
        catch (JsonException e)
        {
            error = e.LineNumber is { } line
                ? $"{file} ist kein gültiges JSON (Zeile {Formatting.Number((int)Math.Min(line + 1, int.MaxValue))})."
                : $"{file} ist kein gültiges JSON.";
            return false;
        }
        catch (InvalidOperationException)
        {
            // Valid JSON that is no text: an escaped lone surrogate ("\uD800") parses, and only
            // reading it as a string throws. Refused like broken JSON, so it never escapes the sync.
            error = $"{file} ist kein gültiges JSON.";
            return false;
        }
    }

    /// <summary>The message for a file over <see cref="WehrdatenArt.MaxBytes"/>.</summary>
    internal static string TooBig(WehrdatenArt art) =>
        $"{art.FileName} ist zu groß (höchstens {Formatting.Number(art.MaxBytes / 1024)} KB).";

    /// <summary>
    /// Reads the text field <paramref name="property"/> of <paramref name="entry"/>, which must be
    /// there; the rules are <see cref="TryText"/>'s.
    /// </summary>
    internal static bool TryRequiredText(JsonElement entry, string property, int max, [NotNullWhen(true)] out string? value, [MaybeNullWhen(true)] out string problem)
    {
        if (!TryText(entry, property, max, required: true, out value, out problem))
        {
            return false;
        }

        if (value is null)
        {
            problem = $"„{property}“ fehlt.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reads the text field <paramref name="property"/> of <paramref name="entry"/>: trimmed, at most
    /// <paramref name="max"/> characters, no control or format character. Missing, null or blank is
    /// null, and a problem only when <paramref name="required"/>.
    /// </summary>
    internal static bool TryText(JsonElement entry, string property, int max, bool required, out string? value, [MaybeNullWhen(true)] out string problem)
    {
        value = null;
        problem = null;
        if (!entry.TryGetProperty(property, out var v) || v.ValueKind == JsonValueKind.Null)
        {
            return Missing(property, required, out problem);
        }

        if (v.ValueKind != JsonValueKind.String)
        {
            problem = $"„{property}“ muss Text in Anführungszeichen sein.";
            return false;
        }

        var text = v.GetString()?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return Missing(property, required, out problem);
        }

        if (text.Length > max)
        {
            problem = $"„{property}“ ist länger als {Formatting.Number(max)} Zeichen.";
            return false;
        }

        if (HasHidden(text))
        {
            problem = $"„{property}“ enthält ein Steuerzeichen.";
            return false;
        }

        value = text;
        return true;
    }

    // A control or format character can hide text or reverse it on screen; nothing a person types in
    // a field of a contact needs one. By rune: one beyond U+FFFF, such as U+E0001, is two surrogates.
    private static bool HasHidden(string text) =>
        text.EnumerateRunes().Any(r => Rune.IsControl(r) || Rune.GetUnicodeCategory(r) == UnicodeCategory.Format);

    private static bool Missing(string property, bool required, [MaybeNullWhen(true)] out string problem)
    {
        problem = required ? $"„{property}“ fehlt." : null;
        return !required;
    }

    // A key that hides control characters or runs long is shown cut, never as it is.
    private static string Shown(string key) =>
        key.Length <= 40 && !HasHidden(key) ? key : "…";

    // The first key that appears twice in one object, anywhere in the file. JsonDocument keeps both and
    // TryGetProperty would answer with one of them, so a file could say two things at once.
    private static string? FindDuplicateKey(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                {
                    if (!seen.Add(property.Name))
                    {
                        return property.Name;
                    }

                    if (FindDuplicateKey(property.Value) is { } inner)
                    {
                        return inner;
                    }
                }

                return null;
            case JsonValueKind.Array:
                return element.EnumerateArray().Select(FindDuplicateKey).FirstOrDefault(k => k is not null);
            default:
                return null;
        }
    }
}
