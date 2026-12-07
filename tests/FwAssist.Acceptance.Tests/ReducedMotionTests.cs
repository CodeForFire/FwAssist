using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Composition;

namespace FwAssist.Acceptance.Tests;

// Android's "Animationen entfernen" is for people whom motion makes ill. The shell is told, and
// with it nothing on any page fades or slides: a change of state just happens (#129).
public class ReducedMotionTests
{
    private static List<string> Moving(PhoneRender phone, string page) =>
        phone.Window.GetVisualDescendants()
            .OfType<Animatable>()
            .Where(a => a.Transitions is { Count: > 0 })
            .Select(a => $"{page}: {a.GetType().Name} {(a as Control)?.Name}")
            .Distinct()
            .ToList();

    private static List<string> MovingOnEveryPage(PhoneRender phone)
    {
        var moving = Moving(phone, "Übersicht");
        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            moving.AddRange(Moving(phone, module.Title));
        }

        phone.Shell.GoHome();
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();
        moving.AddRange(Moving(phone, "Einstellungen"));

        phone.Shell.GoHome();
        phone.Shell.Home.OpenAboutCommand.Execute(null);
        PhoneRender.Settle();
        moving.AddRange(Moving(phone, "Info"));
        return moving;
    }

    [AvaloniaFact]
    public void With_animations_removed_nothing_on_any_page_has_a_transition()
    {
        var phone = new PhoneRender();
        phone.Shell.ReduceMotion = true;
        PhoneRender.Settle();

        var moving = MovingOnEveryPage(phone);

        // Assert.Empty prints only the first few.
        Assert.True(moving.Count == 0, string.Join(Environment.NewLine, moving));
    }

    // The other half: the test above must not pass because nothing ever moves.
    [AvaloniaFact]
    public void Without_the_setting_a_button_still_fades()
    {
        var phone = new PhoneRender();

        Assert.Contains(MovingOnEveryPage(phone), m => m.Contains("Button", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void Turning_the_setting_off_again_brings_the_fades_back()
    {
        var phone = new PhoneRender();
        phone.Shell.ReduceMotion = true;
        PhoneRender.Settle();
        phone.Shell.ReduceMotion = false;
        PhoneRender.Settle();

        Assert.NotEmpty(Moving(phone, "Übersicht"));
    }
}
