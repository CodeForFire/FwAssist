using FwAssist.App.Android.Services;

namespace FwAssist.AppLogic.Tests;

public sealed class LauncherAliasTests
{
    [Fact]
    public void A_window_opened_by_a_helpers_icon_closes_with_that_icon() =>
        Assert.True(LauncherAlias.ClosesWindow("seilwinde", "de.codeforfire.fwassist.launcher.seilwinde"));

    [Theory]
    [InlineData("de.codeforfire.fwassist.launcher.stoppuhr")]
    [InlineData("de.codeforfire.fwassist.MainActivity")]
    [InlineData(null)]
    public void A_window_opened_any_other_way_outlives_the_icon(string? openedAs) =>
        Assert.False(LauncherAlias.ClosesWindow("seilwinde", openedAs));
}
