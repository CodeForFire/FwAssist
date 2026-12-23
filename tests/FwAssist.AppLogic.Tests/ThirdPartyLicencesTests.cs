using System.Text.Json;
using System.Xml.Linq;
using FwAssist.AppLogic.Licences;

namespace FwAssist.AppLogic.Tests;

// Every package the APK ships has its licence in the about page's LIZENZEN section, and every text
// there is the one its package carries (#42).
public class ThirdPartyLicencesTests
{
    private static readonly string Root = RepositoryRoot();

    // The Android head's restore graph, which CI writes by restoring FwAssist.sln: every package the
    // APK can contain, transitive AndroidX libraries included. Missing where only the host solution
    // was restored; ShippedPackages then falls back to what the repository pins.
    private static readonly string AndroidAssets = Path.Join(Root, "src", "FwAssist.App.Android", "obj", "project.assets.json");

    [Fact]
    public void Fwassist_comes_first_under_its_own_mit_licence()
    {
        var fwassist = ThirdPartyLicences.Components[0];

        Assert.Equal("FwAssist", fwassist.Name);
        Assert.Equal("MIT License", fwassist.Licence);
        Assert.Equal(
            Normalise(File.ReadAllText(Path.Join(Root, "LICENSE"))),
            Normalise(ThirdPartyLicences.Read(Assert.Single(fwassist.Documents))));
    }

    [Fact]
    public void The_fonts_come_with_the_ofl_that_names_all_four()
    {
        var fonts = ThirdPartyLicences.Components[1];
        var text = ThirdPartyLicences.Read(Assert.Single(fonts.Documents));

        Assert.Equal("SIL Open Font License 1.1", fonts.Licence);
        Assert.Equal(Normalise(File.ReadAllText(Path.Join(Root, "src", "FwAssist.Ui", "Assets", "Fonts", "OFL.txt"))), Normalise(text));
        Assert.All(["Oswald", "Barlow", "JetBrains Mono", "Inter"], font => Assert.Contains($"The {font} Project Authors", text, StringComparison.Ordinal));
    }

    [Fact]
    public void Every_licence_text_is_embedded()
    {
        var documents = ThirdPartyLicences.Components.SelectMany(c => c.Documents).ToList();

        Assert.All(documents, d => Assert.True(ThirdPartyLicences.Read(d).Length > 500, $"{d.Resource} is empty or cut short."));
    }

    // A text copied into Licences/Texts but named by no component would ship without being shown.
    [Fact]
    public void Every_copied_text_is_shown_by_a_component()
    {
        string[] linked = ["FwAssist-LICENSE", "Fonts-OFL.txt"];
        var copied = Directory.GetFiles(Path.Join(Root, "src", "FwAssist.AppLogic", "Licences", "Texts"))
            .Select(f => Path.GetFileName(f))
            .Where(f => f != "README.md")
            .Order(StringComparer.Ordinal);
        var shown = ThirdPartyLicences.Components.SelectMany(c => c.Documents)
            .Select(d => d.Resource)
            .Except(linked)
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(copied, shown);
    }

    [Fact]
    public void Every_shipped_package_has_its_licence()
    {
        var missing = ShippedPackages()
            .Where(p => !ThirdPartyLicences.BuildOnly.Contains(p, StringComparer.Ordinal) && ThirdPartyLicences.For(p) is null)
            .ToList();

        Assert.True(missing.Count == 0, $"No licence entry in ThirdPartyLicences for: {string.Join(", ", missing)}");
    }

    [Fact]
    public void Every_text_from_a_package_matches_that_package()
    {
        if (!File.Exists(AndroidAssets))
        {
            return;
        }

        using var assets = JsonDocument.Parse(File.ReadAllText(AndroidAssets));
        var folders = assets.RootElement.GetProperty("packageFolders").EnumerateObject().Select(f => f.Name).ToList();
        var stale = new List<string>();
        foreach (var library in assets.RootElement.GetProperty("libraries").EnumerateObject())
        {
            var id = library.Name.Split('/')[0];
            var component = ThirdPartyLicences.For(id);
            if (component is null || ThirdPartyLicences.BuildOnly.Contains(id, StringComparer.Ordinal))
            {
                continue;
            }

            var path = library.Value.GetProperty("path").GetString() ?? string.Empty;
            var folder = folders.Select(f => Path.Join(f, path)).FirstOrDefault(Directory.Exists);
            foreach (var document in component.Documents.Where(d => d.PackageFile is not null))
            {
                var file = folder is null ? null : Path.Join(folder, document.PackageFile);
                if (file is not null && File.Exists(file) && Normalise(File.ReadAllText(file)) != Normalise(ThirdPartyLicences.Read(document)))
                {
                    stale.Add($"{document.Resource} differs from {library.Name}/{document.PackageFile}");
                }
            }
        }

        Assert.True(stale.Count == 0, "Copy the package's text over the stale file in src/FwAssist.AppLogic/Licences/Texts: " + string.Join("; ", stale));
    }

    [Theory]
    [InlineData("Avalonia", "Avalonia")]
    [InlineData("Avalonia.Android", "Avalonia")]
    [InlineData("Xamarin.AndroidX.Core", "AndroidX und Guava ListenableFuture")]
    [InlineData("Xamarin.AndroidX.Camera.Core", "CameraX Core")]
    [InlineData("Xamarin.AndroidX.Camera.Camera2", "AndroidX und Guava ListenableFuture")]
    [InlineData("Xamarin.Google.Guava.ListenableFuture", "AndroidX und Guava ListenableFuture")]
    [InlineData("Xamarin.KotlinX.Coroutines.Core", "Kotlin Coroutines und Serialization")]
    [InlineData("SkiaSharp.NativeAssets.Android", "SkiaSharp und HarfBuzzSharp, mit Skia, HarfBuzz und weiteren Bibliotheken")]
    public void A_package_finds_its_component_by_id_or_prefix(string packageId, string component) =>
        Assert.Equal(component, ThirdPartyLicences.For(packageId)?.Name);

    [Theory]
    [InlineData("AvaloniaEdit")]
    [InlineData("Xamarin.Kotlin.StdLib.Jdk8")]
    [InlineData("Xamarin.AndroidX")]
    [InlineData("xamarin.androidx.core")]
    public void A_prefix_covers_only_what_lies_under_it_and_ids_match_exactly(string packageId) =>
        Assert.Null(ThirdPartyLicences.For(packageId));

    // The Android head's full graph when restored, else the host's locked graph plus the head's own
    // references: everything except transitive Android libraries, which the prefixes cover.
    // The lock file lists our own projects too; they are not packages.
    private static List<string> ShippedPackages()
    {
        if (File.Exists(AndroidAssets))
        {
            using var assets = JsonDocument.Parse(File.ReadAllText(AndroidAssets));
            return assets.RootElement.GetProperty("libraries").EnumerateObject()
                .Where(l => l.Value.GetProperty("type").GetString() == "package")
                .Select(l => l.Name.Split('/')[0])
                .ToList();
        }

        using var locked = JsonDocument.Parse(File.ReadAllText(Path.Join(Root, "src", "FwAssist.Composition", "packages.lock.json")));
        var head = XDocument.Load(Path.Join(Root, "src", "FwAssist.App.Android", "FwAssist.App.Android.csproj"));
        return locked.RootElement.GetProperty("dependencies").EnumerateObject()
            .SelectMany(f => f.Value.EnumerateObject())
            .Where(p => p.Value.GetProperty("type").GetString() != "Project")
            .Select(p => p.Name)
            .Concat(head.Descendants("PackageReference").Select(r => (string?)r.Attribute("Include") ?? string.Empty))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static string Normalise(string text) => text.ReplaceLineEndings("\n");

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Join(dir.FullName, "FwAssist.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("FwAssist.sln not found above " + AppContext.BaseDirectory);
    }
}
