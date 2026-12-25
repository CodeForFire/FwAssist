using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using FwAssist.Core;

namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>
/// Reads <c>kontakte.json</c>, format <c>fwassist.kontakte</c> version 1 (#210). The rules are the ones
/// <c>docs/wehrdaten/kontakte.schema.json</c> states, and a test holds the two together. One entry that
/// breaks a rule fails the whole file: half a Kontaktliste is worse than yesterday's, because nobody
/// notices what is missing. Unknown fields and unknown <c>themen</c> are ignored, so an older app reads
/// a newer file.
/// </summary>
public static class KontaktlisteJson
{
    /// <summary>The version of the format this build reads.</summary>
    public const int Version = 1;

    /// <summary>The largest file that is read.</summary>
    public const int MaxBytes = 262_144;

    /// <summary>The most contacts one file may hold.</summary>
    public const int MaxEintraege = 500;

    /// <summary>The longest <c>name</c>.</summary>
    public const int MaxName = 80;

    /// <summary>The longest <c>funktion</c>.</summary>
    public const int MaxFunktion = 80;

    /// <summary>The longest <c>gruppe</c>.</summary>
    public const int MaxGruppe = 40;

    /// <summary>The longest <c>funkrufname</c>.</summary>
    public const int MaxFunkrufname = 60;

    /// <summary>The longest <c>hinweis</c>.</summary>
    public const int MaxHinweis = 200;

    /// <summary>The most numbers one contact may have.</summary>
    public const int MaxTelefon = 5;

    /// <summary>The longest <c>art</c> of a number.</summary>
    public const int MaxArt = 20;

    /// <summary>The longest <c>nummer</c> as written, before brackets, slashes, hyphens and dots go.</summary>
    public const int MaxNummer = 40;

    /// <summary>The most <c>themen</c> of one contact that are looked at.</summary>
    public const int MaxThemen = 20;

    /// <summary>
    /// The topics through which a contact can reach another helper; the app owns this list. A value
    /// not in it is ignored, not an error, so a file written for a newer app still reads.
    /// </summary>
    public static IReadOnlyList<string> Themen { get; } = ["gefahrgut", "tuis", "zmz", "strahlenschutz", "rth", "wasser", "technik"];

    // What a written number may hold besides digits; anything else makes it no number at all.
    private static string NumberSigns => "  .()/-+";

    /// <summary>The list in <paramref name="json"/>, or false with a German message that says where it fails.</summary>
    public static bool TryParse(ReadOnlyMemory<byte> json, [MaybeNullWhen(false)] out Kontaktliste liste, [MaybeNullWhen(true)] out string error) =>
        WehrdatenJson.TryRead(json, WehrdatenArt.Kontakte, ReadEntries, out liste, out error);

    /// <summary>Null when <paramref name="json"/> is a valid Kontaktliste, otherwise the message.</summary>
    internal static string? Check(ReadOnlyMemory<byte> json) =>
        TryParse(json, out _, out var error) ? null : error;

    private static bool ReadEntries(JsonElement entries, DateOnly stand, [MaybeNullWhen(false)] out Kontaktliste liste, [MaybeNullWhen(true)] out string error)
    {
        liste = null;
        var file = WehrdatenArt.Kontakte.FileName;
        if (entries.GetArrayLength() > MaxEintraege)
        {
            error = $"{file}: mehr als {Formatting.Number(MaxEintraege)} Einträge.";
            return false;
        }

        var kontakte = new List<Kontakt>();
        var number = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            number++;
            if (!TryReadEntry(entry, out var kontakt, out var name, out var problem))
            {
                var where = name is null ? string.Empty : $" ({name})";
                error = $"{file}, Eintrag {Formatting.Number(number)}{where}: {problem}";
                return false;
            }

            kontakte.Add(kontakt);
        }

        liste = new Kontaktliste(stand, kontakte);
        error = null;
        return true;
    }

    // name is out on failure too, once it was read, so the message can say which contact it is.
    private static bool TryReadEntry(JsonElement entry, [MaybeNullWhen(false)] out Kontakt kontakt, out string? name, [MaybeNullWhen(true)] out string problem)
    {
        kontakt = null;
        name = null;
        if (entry.ValueKind != JsonValueKind.Object)
        {
            problem = "Ein Eintrag muss in { … } stehen.";
            return false;
        }

        if (!WehrdatenJson.TryRequiredText(entry, "name", MaxName, out name, out problem) ||
            !WehrdatenJson.TryText(entry, "funktion", MaxFunktion, required: false, out var funktion, out problem) ||
            !WehrdatenJson.TryText(entry, "gruppe", MaxGruppe, required: false, out var gruppe, out problem) ||
            !WehrdatenJson.TryText(entry, "funkrufname", MaxFunkrufname, required: false, out var funkrufname, out problem) ||
            !WehrdatenJson.TryText(entry, "hinweis", MaxHinweis, required: false, out var hinweis, out problem) ||
            !TryReadNumbers(entry, out var telefon, out problem) ||
            !TryReadEmail(entry, out var email, out problem))
        {
            return false;
        }

        if (telefon.Count == 0 && email is null)
        {
            problem = "Telefonnummer oder E-Mail-Adresse fehlt.";
            return false;
        }

        kontakt = new Kontakt(name, funktion, gruppe, funkrufname, hinweis, telefon, email, ReadThemen(entry));
        return true;
    }

    private static bool TryReadNumbers(JsonElement entry, out IReadOnlyList<Telefonnummer> numbers, [MaybeNullWhen(true)] out string problem)
    {
        numbers = [];
        problem = null;
        if (!entry.TryGetProperty("telefon", out var list) || list.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (list.ValueKind != JsonValueKind.Array)
        {
            problem = "„telefon“ muss eine Liste [ … ] sein.";
            return false;
        }

        if (list.GetArrayLength() > MaxTelefon)
        {
            problem = $"mehr als {Formatting.Number(MaxTelefon)} Telefonnummern.";
            return false;
        }

        var read = new List<Telefonnummer>();
        foreach (var item in list.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                problem = "Eine Telefonnummer muss in { … } stehen.";
                return false;
            }

            if (!WehrdatenJson.TryText(item, "art", MaxArt, required: false, out var art, out problem) ||
                !WehrdatenJson.TryRequiredText(item, "nummer", MaxNummer, out var nummer, out problem))
            {
                return false;
            }

            // libphonenumber decides, as in Lagebuch; TelUri builds the URI from its global form.
            if (!PhoneNumber.TryGetGlobalNumber(nummer, out var global) || !TelUri.TryCreate(global, out var tel))
            {
                // Written as a number, it lacks the Vorwahl or has one that does not exist: say so,
                // so the Wehr knows what to add.
                problem = nummer.Any(char.IsAsciiDigit) && nummer.All(c => char.IsAsciiDigit(c) || NumberSigns.Contains(c, StringComparison.Ordinal))
                    ? $"Telefonnummer „{nummer}“ ist nicht vollständig: Es fehlt die Vorwahl, oder es gibt sie nicht. Kurzwahlen wie 112 oder 116 117 gehen nicht."
                    : $"Telefonnummer „{nummer}“ ist keine Nummer.";
                return false;
            }

            read.Add(new Telefonnummer(art, nummer, tel));
        }

        numbers = read;
        return true;
    }

    private static bool TryReadEmail(JsonElement entry, out string? email, [MaybeNullWhen(true)] out string problem)
    {
        if (!WehrdatenJson.TryText(entry, "email", MailUri.MaxLength, required: false, out email, out problem))
        {
            return false;
        }

        if (email is not null && !MailUri.TryCreate(email, out _))
        {
            problem = $"E-Mail-Adresse „{email}“ ist ungültig.";
            email = null;
            return false;
        }

        return true;
    }

    // Only the app's own topics count; anything else in the list is a topic of a newer app, or a typo
    // that must not cost the Wehr its Kontaktliste.
    private static List<string> ReadThemen(JsonElement entry) =>
        entry.TryGetProperty("themen", out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray()
                .Take(MaxThemen)
                .Where(t => t.ValueKind == JsonValueKind.String)
                .Select(t => t.GetString())
                .OfType<string>()
                .Where(t => Themen.Contains(t, StringComparer.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : [];
}
