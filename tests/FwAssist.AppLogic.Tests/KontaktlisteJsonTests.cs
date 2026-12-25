using System.Text;
using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Tests;

public sealed class KontaktlisteJsonTests
{
    private const string Number = """ "telefon": [ { "nummer": "0170 1234567" } ] """;

    private static string File(string eintraege, string format = "fwassist.kontakte", string version = "1", string stand = "\"2026-12-01\"") =>
        $$"""{ "format": "{{format}}", "version": {{version}}, "stand": {{stand}}, "eintraege": [ {{eintraege}} ] }""";

    private static string Entry(string fields) => "{ " + fields + " }";

    private static string Named(string name, string more = Number) => Entry($"\"name\": \"{name}\", {more}");

    private static Kontaktliste Parsed(string json)
    {
        Assert.True(KontaktlisteJson.TryParse(Encoding.UTF8.GetBytes(json), out var liste, out var error), error);
        return liste;
    }

    private static string Refused(string json)
    {
        Assert.False(KontaktlisteJson.TryParse(Encoding.UTF8.GetBytes(json), out var liste, out var error));
        Assert.Null(liste);
        return error;
    }

    private static Kontakt One(string entry) => Assert.Single(Parsed(File(entry)).Eintraege);

    [Fact]
    public void A_full_entry_reads_every_field_in_file_order()
    {
        var liste = Parsed(File(
            """
            { "name": "Integrierte Leitstelle Musterkreis", "gruppe": "Leitstelle",
              "telefon": [ { "art": "Einsatz", "nummer": "+49 30 23125 000" }, { "art": "Verwaltung", "nummer": "030 23125 001" } ],
              "email": "leitstelle@musterkreis.example", "hinweis": "Bei Funkausfall" },
            { "name": "Max Mustermann", "funktion": "Fachberater Gefahrgut", "gruppe": "Fachberater",
              "funkrufname": "Florian Musterkreis 1-10-1", "telefon": [ { "art": "Mobil", "nummer": "0170 1234567" } ],
              "themen": [ "gefahrgut" ] }
            """));

        Assert.Equal(new DateOnly(2026, 12, 1), liste.Stand);
        Assert.Equal(2, liste.Eintraege.Count);
        var leitstelle = liste.Eintraege[0];
        Assert.Equal("Integrierte Leitstelle Musterkreis", leitstelle.Name);
        Assert.Equal("Leitstelle", leitstelle.Gruppe);
        Assert.Equal("leitstelle@musterkreis.example", leitstelle.Email);
        Assert.Equal("Bei Funkausfall", leitstelle.Hinweis);
        Assert.Equal<string?>(["Einsatz", "Verwaltung"], leitstelle.Telefon.Select(t => t.Art));
        Assert.Equal(["+49 30 23125 000", "030 23125 001"], leitstelle.Telefon.Select(t => t.Nummer).ToArray());
        Assert.Equal(["tel:+493023125000", "tel:+493023125001"], leitstelle.Telefon.Select(t => t.Tel.OriginalString).ToArray());
        var berater = liste.Eintraege[1];
        Assert.Equal("Fachberater Gefahrgut", berater.Funktion);
        Assert.Equal("Florian Musterkreis 1-10-1", berater.Funkrufname);
        Assert.Equal(["gefahrgut"], berater.Themen);
        Assert.Null(berater.Email);
    }

    [Fact]
    public void An_empty_list_is_a_valid_file()
    {
        Assert.Empty(Parsed(File(string.Empty)).Eintraege);
    }

    [Fact]
    public void Text_is_trimmed_and_blank_optional_fields_read_as_missing()
    {
        var kontakt = One(Entry($$""" "name": "  Leitstelle  ", "funktion": "   ", "gruppe": null, {{Number}} """));

        Assert.Equal("Leitstelle", kontakt.Name);
        Assert.Null(kontakt.Funktion);
        Assert.Null(kontakt.Gruppe);
    }

    [Theory]
    [InlineData("08141 / 123456", "tel:+498141123456")]
    [InlineData("(08141) 123-456", "tel:+498141123456")]
    [InlineData("0171.1234567", "tel:+491711234567")]
    [InlineData("+49 (0) 8141 123456", "tel:+498141123456")]
    [InlineData("+49(0)8141-123456", "tel:+498141123456")]
    [InlineData("030 23125 000", "tel:+493023125000")]
    [InlineData("030\u00A023125\u00A0000", "tel:+493023125000")]
    public void A_number_is_dialled_in_its_global_form_however_it_is_written(string written, string tel)
    {
        var nummer = Assert.Single(One(Named("Leitstelle", $$""" "telefon": [ { "nummer": "{{written}}" } ] """)).Telefon);

        Assert.Equal(written, nummer.Nummer);
        Assert.Equal(tel, nummer.Tel.OriginalString);
    }

    // A * or # would make the number a USSD code once it reaches the dialer.
    [Theory]
    [InlineData("*#06#")]
    [InlineData("0170 1234567#")]
    [InlineData("*100#")]
    [InlineData("0170,1234")]
    [InlineData("tel:112")]
    [InlineData("0170 abc")]
    [InlineData("()")]
    [InlineData("030 23125\u2013000")]
    public void A_number_that_is_no_plain_number_fails_the_file(string written)
    {
        var error = Refused(File(Named("Max Mustermann", $$""" "telefon": [ { "nummer": "{{written}}" } ] """)));

        Assert.Equal($"kontakte.json, Eintrag 1 (Max Mustermann): Telefonnummer „{written}“ ist keine Nummer.", error);
    }

    // Written as a number, but no Vorwahl, one that does not exist, or a country code without its +:
    // the message says what to add.
    [Theory]
    [InlineData("112")]
    [InlineData("116 117")]
    [InlineData("12345")]
    [InlineData("01234 5678")]
    [InlineData("++49 170 1234567")]
    [InlineData("49 89 1234567")]
    public void A_number_without_its_vorwahl_fails_the_file_and_says_so(string written)
    {
        var error = Refused(File(Named("Max Mustermann", $$""" "telefon": [ { "nummer": "{{written}}" } ] """)));

        Assert.Equal($"kontakte.json, Eintrag 1 (Max Mustermann): Telefonnummer „{written}“ ist nicht vollständig: Es fehlt die Vorwahl, oder es gibt sie nicht. Kurzwahlen wie 112 oder 116 117 gehen nicht.", error);
    }

    [Fact]
    public void The_error_names_the_entry_by_number_and_name()
    {
        var error = Refused(File(Named("Leitstelle") + ", " + Named("Erika Musterfrau", """ "telefon": [ { "nummer": "0170/abc" } ] """)));

        Assert.Equal("kontakte.json, Eintrag 2 (Erika Musterfrau): Telefonnummer „0170/abc“ ist keine Nummer.", error);
    }

    [Fact]
    public void An_entry_without_a_name_is_named_by_its_number_only()
    {
        Assert.Equal("kontakte.json, Eintrag 1: „name“ fehlt.", Refused(File(Entry(Number))));
        Assert.Equal("kontakte.json, Eintrag 1: „name“ fehlt.", Refused(File(Entry(""" "name": "  ", """ + Number))));
    }

    [Fact]
    public void A_contact_needs_a_number_or_an_address()
    {
        Assert.Equal("kontakte.json, Eintrag 1 (Leitstelle): Telefonnummer oder E-Mail-Adresse fehlt.", Refused(File(Entry(""" "name": "Leitstelle" """))));
        Assert.Equal("kontakte.json, Eintrag 1 (Leitstelle): Telefonnummer oder E-Mail-Adresse fehlt.", Refused(File(Entry(""" "name": "Leitstelle", "telefon": [] """))));

        var nurMail = One(Entry(""" "name": "Kreisbrandinspektion", "email": "kbi@musterkreis.example" """));

        Assert.Empty(nurMail.Telefon);
        Assert.Equal("kbi@musterkreis.example", nurMail.Email);
    }

    [Theory]
    [InlineData("name", KontaktlisteJson.MaxName)]
    [InlineData("funktion", KontaktlisteJson.MaxFunktion)]
    [InlineData("gruppe", KontaktlisteJson.MaxGruppe)]
    [InlineData("funkrufname", KontaktlisteJson.MaxFunkrufname)]
    [InlineData("hinweis", KontaktlisteJson.MaxHinweis)]
    public void Each_text_field_holds_its_cap_and_not_one_character_more(string field, int max)
    {
        string With(int length) => field == "name"
            ? Named(new string('a', length))
            : Entry($"\"name\": \"Leitstelle\", \"{field}\": \"{new string('a', length)}\", {Number}");

        Assert.Single(Parsed(File(With(max))).Eintraege);
        Assert.EndsWith($": „{field}“ ist länger als {max} Zeichen.", Refused(File(With(max + 1))), StringComparison.Ordinal);
    }

    [Fact]
    public void The_art_of_a_number_holds_its_cap()
    {
        string With(int length) => Named("Leitstelle", $$""" "telefon": [ { "art": "{{new string('a', length)}}", "nummer": "030 23125 000" } ] """);

        Assert.Single(Parsed(File(With(KontaktlisteJson.MaxArt))).Eintraege);
        Assert.EndsWith("„art“ ist länger als 20 Zeichen.", Refused(File(With(KontaktlisteJson.MaxArt + 1))), StringComparison.Ordinal);
    }

    [Fact]
    public void A_contact_has_at_most_five_numbers()
    {
        string With(int count) => Named("Leitstelle", $"\"telefon\": [ {string.Join(", ", Enumerable.Repeat("""{ "nummer": "030 23125 000" }""", count))} ]");

        Assert.Equal(5, One(With(KontaktlisteJson.MaxTelefon)).Telefon.Count);
        Assert.Equal("kontakte.json, Eintrag 1 (Leitstelle): mehr als 5 Telefonnummern.", Refused(File(With(KontaktlisteJson.MaxTelefon + 1))));
    }

    [Fact]
    public void A_file_holds_at_most_five_hundred_contacts()
    {
        string With(int count) => File(string.Join(", ", Enumerable.Repeat(Named("Leitstelle"), count)));

        Assert.Equal(500, Parsed(With(KontaktlisteJson.MaxEintraege)).Eintraege.Count);
        Assert.Equal("kontakte.json: mehr als 500 Einträge.", Refused(With(KontaktlisteJson.MaxEintraege + 1)));
    }

    [Fact]
    public void A_file_over_the_byte_cap_is_refused_before_it_is_read()
    {
        var padded = File(Named("Leitstelle")) + new string(' ', KontaktlisteJson.MaxBytes);

        Assert.Equal("kontakte.json ist zu groß (höchstens 256 KB).", Refused(padded));
    }

    [Theory]
    [InlineData("\\u0007")]
    [InlineData("\\n")]
    [InlineData("\\u202E")]
    [InlineData("\\u200B")]
    [InlineData("\\uDB40\\uDC01")] // U+E0001, a format character outside the first plane
    public void A_control_or_format_character_in_a_text_fails_the_file(string escaped)
    {
        Assert.Equal("kontakte.json, Eintrag 1: „name“ enthält ein Steuerzeichen.", Refused(File(Named($"Leit{escaped}stelle"))));
    }

    [Theory]
    [InlineData("leitstelle@musterkreis.example?body=Hallo")]
    [InlineData("leitstelle@musterkreis.example&cc=a@b.example")]
    [InlineData("a@b.example, c@d.example")]
    [InlineData("leitstelle@münchen.example")]
    [InlineData("keine-adresse")]
    public void An_address_that_is_no_plain_address_fails_the_file(string address)
    {
        var error = Refused(File(Named("Leitstelle", $$"""{{Number}}, "email": "{{address}}" """)));

        Assert.Equal($"kontakte.json, Eintrag 1 (Leitstelle): E-Mail-Adresse „{address}“ ist ungültig.", error);
    }

    [Fact]
    public void An_address_with_a_line_break_is_refused_for_the_line_break()
    {
        Assert.EndsWith("„email“ enthält ein Steuerzeichen.", Refused(File(Named("Leitstelle", $$"""{{Number}}, "email": "a@b.example\r\nbcc: c@d.example" """))), StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_themen_and_non_text_themen_are_ignored_and_repeats_counted_once()
    {
        var kontakt = One(Named("Leitstelle", $$"""{{Number}}, "themen": [ "gefahrgut", "drohnen", 7, null, "tuis", "gefahrgut" ] """));

        Assert.Equal(["gefahrgut", "tuis"], kontakt.Themen);
    }

    [Fact]
    public void Unknown_fields_are_ignored_so_an_older_app_reads_a_newer_file()
    {
        var json = """
            { "format": "fwassist.kontakte", "version": 1, "stand": "2026-12-01", "herausgeber": "FF Musterstadt",
              "eintraege": [ { "name": "Leitstelle", "fax": "0123", "telefon": [ { "nummer": "030 23125 000", "sms": true } ] } ] }
            """;

        Assert.Equal("Leitstelle", Assert.Single(Parsed(json).Eintraege).Name);
    }

    [Fact]
    public void Comments_and_trailing_commas_are_allowed_because_people_edit_these_files_by_hand()
    {
        var json = """
            {
              // Stand nach der Dienstversammlung
              "format": "fwassist.kontakte", "version": 1, "stand": "2026-12-01",
              "eintraege": [ { "name": "Leitstelle", /* rund um die Uhr */ "telefon": [ { "nummer": "030 23125 000", }, ], }, ],
            }
            """;

        Assert.Single(Parsed(json).Eintraege);
    }

    [Fact]
    public void A_key_twice_in_one_object_fails_the_file()
    {
        Assert.Equal("kontakte.json: „name“ steht zweimal im selben Abschnitt.", Refused(File(Entry(""" "name": "A", "name": "B", """ + Number))));
        Assert.Equal("kontakte.json: „version“ steht zweimal im selben Abschnitt.", Refused("""{ "format": "fwassist.kontakte", "version": 1, "version": 2, "stand": "2026-12-01", "eintraege": [] }"""));
    }

    // The key is shown back to the Wehr's admin; one that hides characters or runs long is not repeated.
    [Fact]
    public void A_twice_used_key_is_named_only_when_it_is_short_and_plain()
    {
        var at40 = new string('k', 40);
        Assert.Equal($"kontakte.json: „{at40}“ steht zweimal im selben Abschnitt.", Refused(File(Named("Leitstelle", $"{Number}, \"{at40}\": 1, \"{at40}\": 2"))));
        var at41 = new string('k', 41);
        Assert.Equal("kontakte.json: „…“ steht zweimal im selben Abschnitt.", Refused(File(Named("Leitstelle", $"{Number}, \"{at41}\": 1, \"{at41}\": 2"))));
        Assert.Equal("kontakte.json: „…“ steht zweimal im selben Abschnitt.", Refused(File(Named("Leitstelle", $"{Number}, \"a\\u202Eb\": 1, \"a\\u202Eb\": 2"))));
    }

    [Fact]
    public void A_file_without_a_format_is_refused()
    {
        Assert.Equal("kontakte.json: „format“ muss „fwassist.kontakte“ sein.", Refused("""{ "version": 1, "stand": "2026-12-01", "eintraege": [] }"""));
        Assert.Equal("kontakte.json: „format“ muss „fwassist.kontakte“ sein.", Refused("""{ "format": 1, "version": 1, "stand": "2026-12-01", "eintraege": [] }"""));
    }

    [Fact]
    public void A_file_of_exactly_the_byte_cap_is_read()
    {
        var json = File(Named("Leitstelle"));
        var padded = json + new string(' ', KontaktlisteJson.MaxBytes - json.Length);

        Assert.Single(Parsed(padded).Eintraege);
    }

    [Fact]
    public void A_higher_version_asks_for_a_newer_app()
    {
        Assert.Equal("Für die Kontakte dieser Wehr ist eine neuere FwAssist-Version nötig.", Refused(File(Named("Leitstelle"), version: "2")));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1.5")]
    [InlineData("\"1\"")]
    public void A_version_that_is_no_whole_number_from_one_is_refused(string version)
    {
        Assert.Equal("kontakte.json: „version“ muss eine ganze Zahl ab 1 sein.", Refused(File(Named("Leitstelle"), version: version)));
    }

    [Theory]
    [InlineData("fwassist.messgeraete")]
    [InlineData("FwAssist.Kontakte")]
    public void A_file_of_another_format_is_refused(string format)
    {
        Assert.Equal("kontakte.json: „format“ muss „fwassist.kontakte“ sein.", Refused(File(Named("Leitstelle"), format: format)));
    }

    [Theory]
    [InlineData("\"01.12.2026\"")]
    [InlineData("\"2026-13-01\"")]
    [InlineData("20261201")]
    public void A_stand_that_is_no_iso_date_is_refused(string stand)
    {
        Assert.Equal("kontakte.json: „stand“ muss ein Datum wie „2026-12-01“ sein.", Refused(File(Named("Leitstelle"), stand: stand)));
    }

    [Fact]
    public void A_file_that_is_no_object_or_no_list_says_so()
    {
        Assert.Equal("kontakte.json: Die Datei muss mit { beginnen.", Refused("[]"));
        Assert.Equal("kontakte.json: „eintraege“ fehlt oder ist keine Liste [ … ].", Refused("""{ "format": "fwassist.kontakte", "version": 1, "stand": "2026-12-01", "eintraege": {} }"""));
        Assert.Equal("kontakte.json, Eintrag 1: Ein Eintrag muss in { … } stehen.", Refused(File("\"Leitstelle\"")));
        Assert.Equal("kontakte.json, Eintrag 1 (Leitstelle): „telefon“ muss eine Liste [ … ] sein.", Refused(File(Entry(""" "name": "Leitstelle", "telefon": "112" """))));
        Assert.Equal("kontakte.json, Eintrag 1 (Leitstelle): Eine Telefonnummer muss in { … } stehen.", Refused(File(Entry(""" "name": "Leitstelle", "telefon": [ "112" ] """))));
        Assert.Equal("kontakte.json, Eintrag 1: „name“ muss Text in Anführungszeichen sein.", Refused(File(Entry(""" "name": 112, """ + Number))));
    }

    [Fact]
    public void Broken_json_names_the_line()
    {
        Assert.Equal("kontakte.json ist kein gültiges JSON (Zeile 3).", Refused("{\n  \"format\": \"fwassist.kontakte\",\n  \"version\": 1 \"stand\": \"2026-12-01\"\n}"));
    }

    [Fact]
    public void Nesting_deeper_than_the_cap_is_refused_as_broken_json()
    {
        var deep = File(Named("Leitstelle", $"{Number}, \"x\": {string.Concat(Enumerable.Repeat("[", 20))}{string.Concat(Enumerable.Repeat("]", 20))}"));

        Assert.StartsWith("kontakte.json ist kein gültiges JSON", Refused(deep), StringComparison.Ordinal);
    }

    // Valid JSON, but no text: a lone surrogate cannot become a string, wherever it stands.
    [Theory]
    [InlineData("""{ "name": "Leit\uD800stelle", "telefon": [ { "nummer": "030 23125 000" } ] }""")]
    [InlineData("""{ "name": "Leitstelle", "telefon": [ { "nummer": "030 23125 000" } ], "themen": [ "\uDC00" ] }""")]
    [InlineData("""{ "name": "Leitstelle", "telefon": [ { "nummer": "030 23125 000" } ], "\uD800": 1, "\uD800": 2 }""")]
    public void A_lone_surrogate_is_refused_as_broken_json_not_thrown(string entry)
    {
        Assert.StartsWith("kontakte.json ist kein gültiges JSON", Refused(File(entry)), StringComparison.Ordinal);
    }

    // Notepad and Excel on Windows save UTF-8 with a byte order mark.
    [Fact]
    public void A_file_saved_with_a_byte_order_mark_is_read()
    {
        byte[] bom = [0xEF, 0xBB, 0xBF];

        Assert.True(KontaktlisteJson.TryParse(bom.Concat(Encoding.UTF8.GetBytes(File(Named("Leitstelle")))).ToArray(), out var liste, out var error), error);
        Assert.Single(liste.Eintraege);
    }

    [Fact]
    public void Bytes_that_are_no_utf8_are_refused_as_broken_json()
    {
        Assert.False(KontaktlisteJson.TryParse(new byte[] { 0x7B, 0xFF, 0xFE, 0x7D }, out _, out var error));
        Assert.StartsWith("kontakte.json ist kein gültiges JSON", error, StringComparison.Ordinal);
    }
}
