namespace FwAssist.Helpers.Schneelast.Tests;

public class SchneelastRechenwegTests
{
    private static readonly SchneelastEingabe Beispiel = new([0.62m, 0.70m, 0.81m], 10m, 1m, 20m, 240m, 1.5m);

    [Fact]
    public void The_example_of_the_issue_is_worked_through_step_by_step() =>
        Assert.Equal(
            [
                "Öffnung des Rohrs: π × (10 cm)² / 4 = 78,5 cm² = 0,00785 m².",
                "Mittel: (0,62 kg + 0,7 kg + 0,81 kg) / 3 = 0,71 kg.",
                "Schnee je m² Dachfläche: 0,71 kg / 0,00785 m² = 91 kg/m².",
                "Dazu Eis, das nicht mitgewogen ist, 9 kg/m² je cm: 1 cm × 9 = 9 kg/m². Zusammen 100 kg/m².",
                "Auf den Grundriss, bei 20° Dachneigung × 1,07 (1 / cos 20°): 100 × 1,07 = 107 kg/m².",
                "100 kg/m² zählen als 1 kN/m²: 1,07 kN/m².",
                "Schwerste Probe, genauso: 0,81 kg / 0,00785 m² = 104 kg/m², mit Eis 113 kg/m², × 1,07 = 121 kg/m² = 1,21 kN/m².",
                "Ganzes Dach: 107 kg/m² × 240 m² = 25.680 kg = 25,7 t.",
                "Anteil an der Statik: 1,07 / 1,5 = 72 %, schwerste Probe 1,21 / 1,5 = 81 %.",
                SchneelastRechenweg.SichereSeite,
            ],
            SchneelastRechenweg.Schritte(Beispiel));

    [Fact]
    public void Before_anything_is_typed_the_names_stand_in_for_the_values() =>
        Assert.Equal(
            [
                "Öffnung des Rohrs: π × Durchmesser² / 4.",
                "Mittel: Gewicht aller Proben / Zahl der Proben.",
                "Schnee je m² Dachfläche: Gewicht / Öffnung.",
                "Dazu Eis, das nicht mitgewogen ist, 9 kg/m² je cm.",
                "Auf den Grundriss: Last je m² Dachfläche × 1 / cos(Dachneigung).",
                "100 kg/m² zählen als 1 kN/m².",
                "Ganzes Dach: Last je m² Grundriss × Grundfläche.",
                "Anteil an der Statik: Last / Schneelast laut Statik.",
                SchneelastRechenweg.SichereSeite,
            ],
            SchneelastRechenweg.Schritte(new([])));

    [Fact]
    public void Values_typed_before_the_first_sample_already_take_their_place()
    {
        var lines = SchneelastRechenweg.Schritte(Beispiel with { ProbenKg = [] });

        Assert.Contains("Öffnung des Rohrs: π × (10 cm)² / 4 = 78,5 cm² = 0,00785 m².", lines);
        Assert.Contains("Dazu Eis, das nicht mitgewogen ist, 9 kg/m² je cm: 1 cm × 9 = 9 kg/m².", lines);
        Assert.Contains("Auf den Grundriss, bei 20° Dachneigung × 1,07 (1 / cos 20°).", lines);
        Assert.Contains("Ganzes Dach: Last je m² Grundriss × Grundfläche.", lines);
        Assert.Contains("Anteil an der Statik: Last / Schneelast laut Statik.", lines);
    }

    [Fact]
    public void One_sample_has_neither_a_mean_nor_a_heaviest()
    {
        var lines = SchneelastRechenweg.Schritte(Beispiel with { ProbenKg = [0.71m] });

        Assert.DoesNotContain(lines, l => l.StartsWith("Mittel", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Contains("chwerste", StringComparison.Ordinal));
        Assert.Contains("Anteil an der Statik: 1,07 / 1,5 = 72 %.", lines);
    }

    [Fact]
    public void A_load_in_kn_keeps_its_two_decimals() =>
        Assert.Contains(
            "100 kg/m² zählen als 1 kN/m²: 1,00 kN/m².",
            SchneelastRechenweg.Schritte(new([0.785m], 10m, null, 0m)));
}
