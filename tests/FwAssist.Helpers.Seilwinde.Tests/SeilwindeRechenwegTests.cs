namespace FwAssist.Helpers.Seilwinde.Tests;

public class SeilwindeRechenwegTests
{
    private static Untergrundklasse Klasse(Untergrund id) => Seilwindevorgaben.Untergruende.Single(u => u.Id == id);

    private static string Text(IReadOnlyList<string> zeilen) => string.Join("\n", zeilen);

    [Fact]
    public void Before_the_Gewicht_is_typed_every_Faktor_of_both_Lastarten_is_named()
    {
        var text = Text(SeilwindeRechenweg.Zeilen(null, Klasse(Untergrund.Wiese), Lastart.Rollt, null, null));

        Assert.Contains("Rollwiderstand, die Last rollt: Gewichtskraft × Faktor. fester Grund 0,04, Wiese 0,15, Schotter 0,2, Acker 0,25.", text, StringComparison.Ordinal);
        Assert.Contains("Gleitwiderstand, die Last rutscht: fester Grund 0,7, Wiese 0,6, Schotter 0,7, Acker 0,8.", text, StringComparison.Ordinal);
        Assert.Contains("Schlamm, ob die Last rollt oder rutscht: bis über Achse 1,0, über Räder 2,0, bis Aufbau 3,0.", text, StringComparison.Ordinal);
        Assert.Contains("je Rolle 10 % Verlust", text, StringComparison.Ordinal);
        Assert.Contains(SeilwindeRechenweg.AufrichtenGenauer, text, StringComparison.Ordinal);
        Assert.EndsWith(SeilwindeRechenweg.SichereSeite, text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_worked_example_shows_the_users_numbers() =>
        Assert.Equal(
            [
                "Gewichtskraft: 1,5 t × 10 kN/t = 15,0 kN.",
                "Rollwiderstand: 15,0 kN × 1,0 (Schlamm bis über Achse) = 15,0 kN.",
                "Neigung: 15,0 kN × sin(6°) = 1,6 kN.",
                "Benötigte Zugkraft: 15,0 kN + 1,6 kN = 16,6 kN.",
                "Direkt: 16 kN, zu wenig. Mit 1 loser Rolle: 16 kN × 2 × 90 % = 28,8 kN, reicht.",
                "Seilkraft am Gerät: 16,6 kN ÷ (2 × 90 %) = 9,3 kN.",
                "Rundschlinge für 16,6 kN: 16,6 kN ÷ 9,81 kN/t = 1,7 t. "
                    + "Direkt grün 2 t × 1 = 2,0 t, geschnürt gelb 3 t × 0,8 = 2,4 t, U-förmig violett 1 t × 2 = 2,0 t.",
                "Rundschlinge für 9,3 kN: 9,3 kN ÷ 9,81 kN/t = 1,0 t. "
                    + "Direkt violett 1 t × 1 = 1,0 t, geschnürt grün 2 t × 0,8 = 1,6 t, U-förmig violett 1 t × 2 = 2,0 t.",
                Seilwindevorgaben.UFoermigHinweis,
                SeilwindeRechenweg.Umlenkrolle,
                "Aufrichten aus der Seitenlage: 15,0 kN ÷ 2 = 7,5 kN. " + SeilwindeRechenweg.AufrichtenGenauer,
                SeilwindeRechenweg.SichereSeite,
            ],
            SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.SchlammAchse), Lastart.Rollt, 6m, 16m));

    [Fact]
    public void A_sliding_load_names_the_Gleitwiderstand()
    {
        var text = Text(SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.FesterGrund), Lastart.Rutscht, null, 50m));

        Assert.Contains("Gleitwiderstand: 15,0 kN × 0,7 (fester Grund) = 10,5 kN.", text, StringComparison.Ordinal);
        Assert.Contains("Neigung: 15,0 kN × sin(0°) = 0,0 kN.", text, StringComparison.Ordinal);
        Assert.Contains("Direkt: 50 kN, reicht.", text, StringComparison.Ordinal);
        Assert.Contains("Seilkraft am Gerät: 10,5 kN ÷ 1 = 10,5 kN.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_Rollen_name_the_missing_force_and_the_feste_Rolle()
    {
        var text = Text(SeilwindeRechenweg.Zeilen(1.7m, Klasse(Untergrund.SchlammRaeder), Lastart.Rollt, 6m, 16m));

        Assert.Contains(
            "Direkt: 16 kN, zu wenig. Mit 1 loser Rolle: 16 kN × 2 × 90 % = 28,8 kN, zu wenig, es fehlen 7,0 kN. "
                + "Mit 2 Rollen: 16 kN × 3 × 81 % = 38,8 kN, reicht.",
            text,
            StringComparison.Ordinal);
        Assert.Contains("Seilkraft am Gerät: 35,8 kN ÷ (3 × 81 %) = 14,8 kN.", text, StringComparison.Ordinal);
        Assert.Contains("Feste Rolle: 2 Stränge × 14,8 kN = 29,6 kN.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_reaching_names_the_gap_and_no_Seilkraft()
    {
        var text = Text(SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.SchlammAufbau), Lastart.Rollt, 10m, 16m));

        Assert.Contains("Mit 2 Rollen: 16 kN × 3 × 81 % = 38,8 kN, zu wenig, es fehlen 8,9 kN.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Seilkraft am Gerät", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_device_the_Zugkraft_is_worked_out_and_the_Rollen_show_their_rule()
    {
        var text = Text(SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.Wiese), Lastart.Rollt, 6m, null));

        Assert.Contains("Benötigte Zugkraft: 2,3 kN + 1,6 kN = 3,9 kN.", text, StringComparison.Ordinal);
        Assert.Contains("Lose Rollen: so wenig wie möglich, je Rolle 10 % Verlust.", text, StringComparison.Ordinal);
    }

    // Every result on the screen appears in the explanation, so each can be recomputed by hand.
    [Theory]
    [InlineData(1.5, Untergrund.SchlammAchse, Lastart.Rollt, 6, 16)]
    [InlineData(1.7, Untergrund.SchlammRaeder, Lastart.Rollt, 6, 16)]
    [InlineData(1.5, Untergrund.SchlammAufbau, Lastart.Rollt, 10, 16)]
    [InlineData(18, Untergrund.Acker, Lastart.Rutscht, 50, 50)]
    [InlineData(3, Untergrund.Wiese, Lastart.Rollt, 0, 32)]
    public void Every_result_appears_in_the_explanation(double tonnen, Untergrund untergrund, Lastart last, int grad, int nenn)
    {
        var vm = new SeilwindeViewModel(new FwAssist.AppLogic.Services.InMemoryHelperSettings(), new FwAssist.AppLogic.Services.InMemoryHelperSettings());
        vm.Gewicht.Text = ((decimal)tonnen).ToString(System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        vm.Untergruende.Single(u => Equals(u.Wert, untergrund)).IsSelected = true;
        vm.Lasten.Single(l => Equals(l.Wert, last)).IsSelected = true;
        vm.Neigung.Text = grad.ToString(System.Globalization.CultureInfo.InvariantCulture);
        vm.Nennzugkraft.Text = nenn.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var text = Text(vm.Rechenweg);

        Assert.Contains($"= {vm.Zugkraft}.", text, StringComparison.Ordinal);
        foreach (var zeile in vm.Results)
        {
            Assert.Contains(zeile.Value, text, StringComparison.Ordinal);
        }

        Assert.NotEmpty(vm.Results);
    }

    [Fact]
    public void Before_the_Gewicht_is_typed_the_Rundschlinge_rule_names_every_colour_and_Anschlagart()
    {
        var text = Text(SeilwindeRechenweg.Zeilen(null, Klasse(Untergrund.Wiese), Lastart.Rollt, null, null));

        Assert.Contains(
            "Rundschlinge: Kraft ÷ 9,81 kN/t, dann die kleinste, die das trägt, direkt × 1, geschnürt × 0,8, U-förmig × 2. "
                + "Violett 1 t, grün 2 t, gelb 3 t, grau 4 t, rot 5 t, braun 6 t, blau 8 t, orange 10 t. "
                + Seilwindevorgaben.UFoermigHinweis,
            text,
            StringComparison.Ordinal);
        Assert.Contains(SeilwindeRechenweg.Umlenkrolle, text, StringComparison.Ordinal);
        Assert.Contains("bis 90° 2 × Seilkraft, bis 120° 1,5 ×, ab 120° 1 ×", SeilwindeRechenweg.Umlenkrolle, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_device_the_Rundschlinge_for_the_Last_is_still_worked_through()
    {
        var zeilen = SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.SchlammAchse), Lastart.Rollt, 6m, null);

        Assert.Contains(SeilwindeRechenweg.Rundschlinge(16.6m), zeilen);
        Assert.DoesNotContain(
            SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.SchlammAchse), Lastart.Rollt, null, null),
            z => z.StartsWith("Rundschlinge für", StringComparison.Ordinal));
    }

    [Fact]
    public void A_refused_Neigung_names_no_Rundschlinge()
    {
        var zeilen = SeilwindeRechenweg.Zeilen(1.5m, Klasse(Untergrund.SchlammAchse), Lastart.Rollt, null, 16m);

        Assert.DoesNotContain(zeilen, z => z.StartsWith("Rundschlinge", StringComparison.Ordinal));
        Assert.DoesNotContain(Seilwindevorgaben.UFoermigHinweis, zeilen);
    }

    [Fact]
    public void A_force_no_Rundschlinge_carries_says_so()
    {
        Assert.Equal(
            "Rundschlinge für 250,0 kN: 250,0 kN ÷ 9,81 kN/t = 25,5 t. "
                + "Direkt keine, orange 10 t × 1 = 10,0 t reicht nicht, geschnürt keine, orange 10 t × 0,8 = 8,0 t reicht nicht, "
                + "U-förmig keine, orange 10 t × 2 = 20,0 t reicht nicht.",
            SeilwindeRechenweg.Rundschlinge(250m));
    }

    [Fact]
    public void Two_Rollen_work_the_feste_Rolle_through_as_its_own_Rundschlinge()
    {
        var zeilen = SeilwindeRechenweg.Zeilen(1.7m, Klasse(Untergrund.SchlammRaeder), Lastart.Rollt, 6m, 16m);

        Assert.Equal(
            ["35,8 kN", "29,6 kN", "14,8 kN"],
            zeilen.Where(z => z.StartsWith("Rundschlinge für ", StringComparison.Ordinal))
                .Select(z => z["Rundschlinge für ".Length..z.IndexOf(':', StringComparison.Ordinal)]));
    }
}
