using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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

    // What an editor passes and the app then refuses costs the Wehr a round trip, so the patterns
    // say no where the parser does.
    [Theory]
    [InlineData("stand", "2026-12-01", true)]
    [InlineData("stand", "2028-02-29", true)]
    [InlineData("stand", "2026-13-01", false)]
    [InlineData("stand", "2026-02-30", false)]
    [InlineData("stand", "2026-04-31", false)]
    [InlineData("name", "Leitstelle", true)]
    [InlineData("name", "   ", false)]
    [InlineData("email", "max.o'mustermann+ff@sub.feuer-wehr.example", true)]
    [InlineData("email", "a..b@c.example", false)]
    [InlineData("email", ".a@c.example", false)]
    [InlineData("email", "a.@c.example", false)]
    [InlineData("email", "a@-b.example", false)]
    [InlineData("email", "a@b-.example", false)]
    [InlineData("email", "a@example", false)]
    [InlineData("email", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa@b.example", false)]
    [InlineData("nummer", "+49 (0) 8141 / 123-456", true)]
    [InlineData("nummer", "()", false)]
    [InlineData("nummer", "123456789012345678901", false)]
    public void The_schemas_patterns_agree_with_the_parser(string field, string value, bool valid)
    {
        var schema = Schema();
        var definition = field switch
        {
            "stand" => schema.GetProperty("properties").GetProperty(field),
            "nummer" => schema.GetProperty("$defs").GetProperty("telefonnummer").GetProperty("properties").GetProperty(field),
            _ => schema.GetProperty("$defs").GetProperty("kontakt").GetProperty("properties").GetProperty(field),
        };
        var pattern = definition.GetProperty("pattern").GetString() ?? string.Empty;
        string Or(string name, string otherwise) => string.Equals(field, name, StringComparison.Ordinal) ? value : otherwise;
        var file = $$"""
            { "format": "fwassist.kontakte", "version": 1, "stand": "{{Or("stand", "2026-12-01")}}", "eintraege": [
              { "name": "{{Or("name", "Leitstelle")}}", "email": "{{Or("email", "a@b.example")}}",
                "telefon": [ { "nummer": "{{Or("nummer", "08141 123456")}}" } ] } ] }
            """;

        Assert.Equal(valid, Regex.IsMatch(value, pattern, RegexOptions.ECMAScript, TimeSpan.FromSeconds(1)));
        Assert.Equal(valid, KontaktlisteJson.TryParse(Encoding.UTF8.GetBytes(file), out _, out _));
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
