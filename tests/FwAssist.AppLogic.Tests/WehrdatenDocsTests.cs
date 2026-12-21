using System.Text.Json;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Tests;

/// <summary>
/// Holds <c>docs/wehrdaten/</c>, the guide a Wehr follows, to the parser: every example parses, and the
/// schema states the same caps, required fields and topics the code enforces. A change to one that
/// forgets the other fails here.
/// </summary>
public sealed class WehrdatenDocsTests
{
    private static readonly string Docs = Path.Join(AppContext.BaseDirectory, "wehrdaten");

    private static JsonElement Schema()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Join(Docs, "kontakte.schema.json")));
        return doc.RootElement.Clone();
    }

    private static string[] Strings(JsonElement array) =>
        array.EnumerateArray().Select(e => e.GetString()).OfType<string>().ToArray();

    private static int Int(JsonElement element, string property) => element.GetProperty(property).GetInt32();

    [Fact]
    public void Every_example_parses_with_the_apps_own_parser()
    {
        var examples = Directory.GetFiles(Path.Join(Docs, "beispiele"), "*.json");

        Assert.NotEmpty(examples);
        foreach (var example in examples)
        {
            Assert.True(KontaktlisteJson.TryParse(File.ReadAllBytes(example), out var liste, out var error), $"{example}: {error}");
            Assert.NotEmpty(liste.Eintraege);
        }
    }

    [Fact]
    public void The_example_uses_every_field_so_the_guide_shows_each_one()
    {
        Assert.True(KontaktlisteJson.TryParse(File.ReadAllBytes(Path.Join(Docs, "beispiele", "kontakte.json")), out var liste, out _));
        var all = liste.Eintraege;

        Assert.Contains(all, k => k.Funktion is not null);
        Assert.Contains(all, k => k.Gruppe is not null);
        Assert.Contains(all, k => k.Funkrufname is not null);
        Assert.Contains(all, k => k.Hinweis is not null);
        Assert.Contains(all, k => k.Email is not null);
        Assert.Contains(all, k => k.Themen.Count > 0);
        Assert.Contains(all, k => k.Telefon.Count > 1);
        Assert.Contains(all, k => k.Telefon.Count == 0);
    }

    [Fact]
    public void The_schemas_envelope_matches_the_code()
    {
        var schema = Schema();
        var properties = schema.GetProperty("properties");

        Assert.Equal(["format", "version", "stand", "eintraege"], Strings(schema.GetProperty("required")));
        Assert.Equal(WehrdatenArt.Kontakte.Format, properties.GetProperty("format").GetProperty("const").GetString());
        Assert.Equal(KontaktlisteJson.Version, Int(properties.GetProperty("version"), "maximum"));
        Assert.Equal(KontaktlisteJson.MaxEintraege, Int(properties.GetProperty("eintraege"), "maxItems"));
    }

    [Fact]
    public void The_schemas_contact_states_the_codes_caps_and_topics()
    {
        var kontakt = Schema().GetProperty("$defs").GetProperty("kontakt");
        var fields = kontakt.GetProperty("properties");

        Assert.Equal(["name"], Strings(kontakt.GetProperty("required")));
        Assert.Equal(KontaktlisteJson.MaxName, Int(fields.GetProperty("name"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxFunktion, Int(fields.GetProperty("funktion"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxGruppe, Int(fields.GetProperty("gruppe"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxFunkrufname, Int(fields.GetProperty("funkrufname"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxHinweis, Int(fields.GetProperty("hinweis"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxTelefon, Int(fields.GetProperty("telefon"), "maxItems"));
        Assert.Equal(MailUri.MaxLength, Int(fields.GetProperty("email"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxThemen, Int(fields.GetProperty("themen"), "maxItems"));
        Assert.Equal(KontaktlisteJson.Themen, Strings(fields.GetProperty("themen").GetProperty("items").GetProperty("enum")));
        Assert.Equal(
            ["telefon", "email"],
            kontakt.GetProperty("anyOf").EnumerateArray().SelectMany(a => Strings(a.GetProperty("required"))).ToArray());
    }

    [Fact]
    public void The_schemas_number_states_the_codes_caps()
    {
        var nummer = Schema().GetProperty("$defs").GetProperty("telefonnummer");
        var fields = nummer.GetProperty("properties");

        Assert.Equal(["nummer"], Strings(nummer.GetProperty("required")));
        Assert.Equal(KontaktlisteJson.MaxArt, Int(fields.GetProperty("art"), "maxLength"));
        Assert.Equal(KontaktlisteJson.MaxNummer, Int(fields.GetProperty("nummer"), "maxLength"));
    }
}
