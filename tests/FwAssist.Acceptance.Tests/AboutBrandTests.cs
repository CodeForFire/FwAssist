using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Acceptance.Tests;

/// <summary>
/// The page Über FwAssist shows whose app this is, as CodeForFire/brand asks: the app's own icon,
/// and a small helmet beside "Ein Projekt von CodeForFire".
/// </summary>
public class AboutBrandTests
{
    [AvaloniaFact]
    public void The_about_page_shows_the_icon_of_the_app_beside_the_version()
    {
        var phone = AboutPage(AppTheme.Dunkel);

        var icon = Picture(phone, "AppIcon");
        var version = phone.Window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "Version");

        Assert.True(Left(phone, icon) + icon.Bounds.Width < Left(phone, version), "The icon does not stand before the version.");
    }

    [AvaloniaFact]
    public void The_helmet_stands_beside_the_name_of_the_project()
    {
        var phone = AboutPage(AppTheme.Dunkel);

        var helmet = Picture(phone, "CodeForFireHelmet");
        var project = phone.Window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Ein Projekt von CodeForFire");

        Assert.True(Left(phone, helmet) + helmet.Bounds.Width < Left(phone, project), "The helmet does not stand before the text.");
    }

    // The brand draws the helmet once for a dark ground and once for a light one.
    [AvaloniaFact]
    public void The_helmet_follows_the_theme()
    {
        var phone = AboutPage(AppTheme.Dunkel);
        var dark = Picture(phone, "CodeForFireHelmet").Source;

        phone.Shell.Theme.Selected = AppTheme.Hell;
        PhoneRender.Settle();

        Assert.NotSame(dark, Picture(phone, "CodeForFireHelmet").Source);
    }

    // The words beside them say the same, so TalkBack does not stop at the pictures.
    [AvaloniaTheory]
    [InlineData("AppIcon")]
    [InlineData("CodeForFireHelmet")]
    public void A_screen_reader_skips_the_pictures(string name)
    {
        var picture = Picture(AboutPage(AppTheme.Dunkel), name);

        Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(picture));
    }

    private static PhoneRender AboutPage(AppTheme theme)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        phone.Shell.Home.OpenAboutCommand.Execute(null);
        PhoneRender.Settle();
        return phone;
    }

    private static Image Picture(PhoneRender phone, string name)
    {
        var picture = Assert.Single(phone.Window.GetVisualDescendants().OfType<Image>(), i => i.Name == name);
        Assert.True(picture.IsEffectivelyVisible);
        Assert.NotNull(picture.Source);
        Assert.True(picture.Bounds.Width >= 24 && picture.Bounds.Height >= 24, $"{name} is {picture.Bounds.Size}.");
        return picture;
    }

    private static double Left(PhoneRender phone, Control control) =>
        control.TranslatePoint(default, phone.Window)?.X ?? throw new InvalidOperationException($"{control.Name} is not in the window.");
}
