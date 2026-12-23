using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// The first start: nothing opens before the disclaimer is ticked and confirmed (#279). The tests
// that walk every page start past it, so what they hold is checked for it here.
public class DisclaimerTests
{
    private static T Named<T>(PhoneRender phone, string name)
        where T : Control =>
        phone.Window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    private static double MiddleOf(PhoneRender phone, Control control) =>
        control.TranslatePoint(new Point(0, control.Bounds.Height / 2), phone.Window)?.Y
            ?? throw new InvalidOperationException("The control is not in the window.");

    private static void Tap(PhoneRender phone, Control target)
    {
        var at = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), phone.Window)
            ?? throw new InvalidOperationException("The control is not in the window.");
        phone.Window.MouseDown(at, MouseButton.Left);
        phone.Window.MouseUp(at, MouseButton.Left);
        PhoneRender.Settle();
    }

    [AvaloniaFact]
    public void The_first_start_opens_the_app_only_after_the_checkbox_and_weiter()
    {
        var phone = new PhoneRender(firstStart: true);
        Assert.False(Named<Button>(phone, "HomeButton").IsVisible);
        Assert.All(DisclaimerViewModel.Paragraphs, p => Assert.Contains(phone.Window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == p));
        phone.Capture("70-hinweis.png");

        Tap(phone, Named<Button>(phone, "AcceptButton"));
        Assert.IsType<DisclaimerViewModel>(phone.Shell.Current);

        var box = Named<CheckBox>(phone, "Confirm");
        Assert.Equal(
            MiddleOf(phone, box.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "NormalRectangle")),
            MiddleOf(phone, box.GetVisualDescendants().OfType<TextBlock>().Single()),
            tolerance: 1.5);

        Tap(phone, box);
        phone.Capture("71-hinweis-bestaetigt.png");
        Tap(phone, Named<Button>(phone, "AcceptButton"));

        Assert.True(phone.Shell.IsHome);
    }

    [AvaloniaTheory]
    [InlineData(412, 915, 1.0)]
    [InlineData(412, 915, 2.0)]
    [InlineData(360, 640, 2.0)]
    [InlineData(915, 412, 1.0)]
    public void The_checkbox_and_weiter_stay_on_the_screen_and_whole(int width, int height, double fontScale)
    {
        var phone = new PhoneRender(firstStart: true);
        phone.Window.Width = width;
        phone.Window.Height = height;
        phone.Shell.TextSize.SystemScale = fontScale;
        phone.Shell.ReduceMotion = true;
        PhoneRender.Settle();

        foreach (var control in new Control[] { Named<CheckBox>(phone, "Confirm"), Named<Button>(phone, "AcceptButton") })
        {
            var bottom = control.TranslatePoint(new Point(0, control.Bounds.Height), phone.Window)?.Y;
            Assert.True(control.Bounds.Height >= 48 - 0.5, $"{control.Name} is {control.Bounds.Height} high.");
            Assert.True(bottom <= height, $"{control.Name} ends at {bottom}.");
            Assert.Null(control.Transitions);
        }

        var label = Named<CheckBox>(phone, "Confirm").GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.True(label.TextLayout.Width <= label.Bounds.Width + 1, "The checkbox's text is cut off.");
        Assert.True(label.TextLayout.Height <= label.Bounds.Height + 1, "The checkbox's text is cut off.");
        var scroller = Named<ItemsControl>(phone, "Paragraphs").FindAncestorOfType<ScrollViewer>();
        Assert.True(scroller?.Viewport.Height >= 80, $"The text has {scroller?.Viewport.Height} to scroll in.");
        phone.Capture(FormattableString.Invariant($"hinweis-{width}x{height}-{fontScale * 100:0}.png"));
    }

    [AvaloniaFact]
    public void A_screen_reader_stops_once_on_the_checkbox_and_reads_its_text()
    {
        var phone = new PhoneRender(firstStart: true);

        var box = Named<CheckBox>(phone, "Confirm");

        Assert.Equal(DisclaimerViewModel.ConfirmationText, AutomationProperties.GetName(box));
        Assert.All(box.GetVisualDescendants().OfType<TextBlock>(), t => Assert.Contains(t.GetVisualAncestors(), a => a is SilentContent));
    }

    [AvaloniaFact]
    public void Info_shows_the_disclaimer_again()
    {
        var phone = new PhoneRender();
        phone.Shell.Home.OpenAboutCommand.Execute(null);
        PhoneRender.Settle();
        phone.Capture("72-info.png");

        var texts = Named<ItemsControl>(phone, "Disclaimer").GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text);

        Assert.Equal(DisclaimerViewModel.Paragraphs, texts);
    }
}
