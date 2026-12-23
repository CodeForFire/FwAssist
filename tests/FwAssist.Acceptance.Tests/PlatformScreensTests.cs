using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FwAssist.Ui.Services;

namespace FwAssist.Acceptance.Tests;

// PlatformScreens reads a private field of Avalonia's. An update that renames it has to fail here
// and not on a phone, where it would crash the app each time an Activity closes (#276).
public class PlatformScreensTests
{
    [AvaloniaFact]
    public void The_platform_object_behind_the_screens_can_be_reached()
    {
        var window = new Window();

        Assert.NotNull(PlatformScreens.Of(window));
    }

    [AvaloniaFact]
    public void Without_a_top_level_there_is_no_platform_object()
    {
        Assert.Null(PlatformScreens.Of(null));
    }
}
