namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>What a test knows to be there, without asking for null each time.</summary>
internal static class StreckeErweiterungen
{
    public static Pumpenplan Geplant(this SchlauchstreckeViewModel strecke)
    {
        Assert.NotNull(strecke.Plan);
        return strecke.Plan;
    }

    public static Strecke Gelegt(this SchlauchstreckeViewModel strecke)
    {
        Assert.NotNull(strecke.Strecke);
        return strecke.Strecke;
    }
}
