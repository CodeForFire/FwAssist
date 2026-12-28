using System.Xml.Linq;

namespace FwAssist.Acceptance.Tests;

// The app's own icon comes from CodeForFire/brand (brand.json). The brand has no round icon for
// Android below API 26, so that one is FwAssist's and has to follow the brand's symbol and red.
public class LauncherIconTests
{
    private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

    [Fact]
    public void The_adaptive_icon_takes_its_three_layers_from_the_brand()
    {
        var layers = Resource("drawable-anydpi-v26", "ic_launcher.xml").Elements()
            .Select(e => $"{e.Name.LocalName}: {(string?)e.Attribute(Android + "drawable")}");

        Assert.Equal(
            ["background: @drawable/icon_background", "foreground: @drawable/icon_foreground", "monochrome: @drawable/icon_monochrome"],
            layers);
    }

    [Fact]
    public void The_round_icon_below_API_26_shows_the_brands_symbol()
    {
        var symbol = Assert.Single(PathAttributes("icon_foreground.xml", "pathData"));

        Assert.Equal(symbol, PathAttributes("ic_launcher.xml", "pathData")[^1]);
    }

    [Fact]
    public void The_round_icon_below_API_26_has_the_brands_red()
    {
        var red = Assert.Single(PathAttributes("icon_background.xml", "fillColor"));
        var ours = Resource("values", "colors.xml").Elements("color").Single(c => (string?)c.Attribute("name") == "icon_signal");

        Assert.Equal(red, ours.Value);
        Assert.Equal("@color/icon_signal", PathAttributes("ic_launcher.xml", "fillColor")[0]);
    }

    private static List<string> PathAttributes(string drawable, string attribute) =>
        Resource("drawable", drawable).Descendants("path")
            .Select(p => (string?)p.Attribute(Android + attribute) ?? string.Empty)
            .ToList();

    private static XElement Resource(string folder, string file)
    {
        var root = XDocument.Load(Path.Join(RepositoryRoot(), "src", "FwAssist.App.Android", "Resources", folder, file)).Root;
        Assert.NotNull(root);
        return root;
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Join(dir.FullName, "FwAssist.Host.slnf")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found above the test binaries.");
    }
}
