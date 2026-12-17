using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Helpers.Tuis;

namespace FwAssist.Acceptance.Tests;

// A ticked CheckBox takes the theme's ActiveColor, not Fluent's accent blue (#205). The style names
// two parts of Fluent's template, and nothing warns when a theme update renames one (#129): this
// finds them by name and fails instead.
public class CheckBoxThemeTests
{
    [AvaloniaTheory]
    [InlineData(AppTheme.Dunkel)]
    [InlineData(AppTheme.Hell)]
    public void A_ticked_checkbox_is_active_green_with_a_tick_in_the_page_colour(AppTheme theme)
    {
        var phone = new PhoneRender();
        phone.Shell.Theme.Selected = theme;
        phone.Shell.Open(TuisModule.HelperId);
        PhoneRender.Settle();
        var vm = phone.Window.GetVisualDescendants().OfType<Control>()
            .Select(c => c.DataContext).OfType<TuisViewModel>().First();
        vm.IsBereithalten = true;
        vm.Angaben[0].Durchgegeben = true;
        PhoneRender.Settle();

        var box = phone.Window.GetVisualDescendants().OfType<CheckBox>().First(c => c.IsChecked == true);
        var rectangle = box.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "NormalRectangle");
        var glyph = box.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single(p => p.Name == "CheckGlyph");

        Assert.Equal(Colour(phone, "ActiveColor"), Assert.IsAssignableFrom<ISolidColorBrush>(rectangle.Background).Color);
        Assert.Equal(Colour(phone, "ActiveColor"), Assert.IsAssignableFrom<ISolidColorBrush>(rectangle.BorderBrush).Color);
        Assert.Equal(Colour(phone, "AppBgColor"), Assert.IsAssignableFrom<ISolidColorBrush>(glyph.Fill).Color);
    }

    private static Color Colour(PhoneRender phone, string key)
    {
        Assert.True(phone.Window.TryFindResource(key, phone.Window.ActualThemeVariant, out var value), $"The theme has no {key}.");
        return Assert.IsType<Color>(value);
    }
}
