namespace FwAssist.AppLogic.Licences;

/// <summary>
/// FwAssist's own licence and that of everything the APK ships from others (#42), for the LIZENZEN
/// section of the about page. The texts are copied verbatim from the NuGet packages and .NET
/// workload packs they arrive in, or from the project's repository where a package carries none;
/// <c>Licences/Texts/README.md</c> lists each origin. <c>ThirdPartyLicencesTests</c> fails when a
/// shipped package has no entry here, and when a text no longer matches its package.
/// </summary>
public static class ThirdPartyLicences
{
    private const string ResourcePrefix = "FwAssist.Licences.";

    private const string Mit = "MIT License";
    private const string MitAndNotices = "MIT License, enthaltene Bibliotheken unter ihren eigenen Lizenzen";
    private const string Apache = "Apache License 2.0";
    private const string ApacheAndMit = "Apache License 2.0, die Bindungen von Microsoft unter der MIT License";

    private static readonly LicenceDocument XamarinLicence = new("LICENSE.md", "Xamarin-LICENSE.md", "LICENSE.md");
    private static readonly LicenceDocument SkiaSharpLicence = new("LICENSE.txt", "SkiaSharp-LICENSE.txt", "LICENSE.txt");
    private static readonly LicenceDocument DotNetLicence = new("LICENSE.TXT", "DotNet-LICENSE.TXT");

    /// <summary>
    /// Packages used only while building, never shipped in the APK: the analyzers, Avalonia's build
    /// telemetry and the trimmer.
    /// </summary>
    public static IReadOnlyList<string> BuildOnly { get; } = ["Avalonia.BuildServices", "Microsoft.NET.ILLink.Tasks", "StyleCop.Analyzers"];

    /// <summary>FwAssist first, then the fonts, then the rest in the order they sit under the app.</summary>
    public static IReadOnlyList<ThirdPartyComponent> Components { get; } =
    [
        new("FwAssist", Mit, [], [new("LICENSE", "FwAssist-LICENSE")]),
        new("Schriften Oswald, Barlow, JetBrains Mono und Inter", "SIL Open Font License 1.1", [], [new("OFL.txt", "Fonts-OFL.txt")]),
        new("Avalonia", Mit, ["Avalonia", "Avalonia.*"], [new("licence.md", "Avalonia-licence.md")]),
        new("MicroCom.Runtime", Mit, ["MicroCom.Runtime"], [new("LICENSE", "MicroCom-LICENSE")]),
        new(
            "CommunityToolkit.Mvvm",
            Mit,
            ["CommunityToolkit.Mvvm"],
            [new("License.md", "CommunityToolkit.Mvvm-License.md", "License.md"), new("ThirdPartyNotices.txt", "CommunityToolkit.Mvvm-ThirdPartyNotices.txt", "ThirdPartyNotices.txt")]),
        new("ZXing.Net", Apache, ["ZXing.Net"], [new("COPYING", "ZXing.Net-LICENSE.txt")]),
        new("Microsoft.Data.Sqlite", Mit, ["Microsoft.Data.Sqlite", "Microsoft.Data.Sqlite.Core"], [new("LICENSE.txt", "Microsoft.Data.Sqlite-LICENSE.txt")]),
        new("SQLitePCLRaw", Apache, ["SQLitePCLRaw.*"], [new("LICENSE.TXT", "SQLitePCLRaw-LICENSE.TXT")]),
        new("SQLite", "Gemeinfrei (Public Domain)", ["SQLite"], [new("copyright.html", "SQLite-copyright.txt")]),
        new("libphonenumber-csharp", Apache, ["libphonenumber-csharp"], [new("LICENSE", "libphonenumber-csharp-LICENSE.txt")]),
        new(
            "SkiaSharp und HarfBuzzSharp, mit Skia, HarfBuzz und weiteren Bibliotheken",
            MitAndNotices,
            ["SkiaSharp", "SkiaSharp.*", "HarfBuzzSharp", "HarfBuzzSharp.*"],
            [SkiaSharpLicence, new("THIRD-PARTY-NOTICES.txt", "SkiaSharp-THIRD-PARTY-NOTICES.txt", "THIRD-PARTY-NOTICES.txt")]),

        // Before the AndroidX entry, whose prefix also covers it: CameraX Core's notices add a BSD-3-Clause section.
        Xamarin("CameraX Core", ["Xamarin.AndroidX.Camera.Core"], "CameraX.Core-THIRD-PARTY-NOTICES.txt"),
        Xamarin("AndroidX und Guava ListenableFuture", ["Xamarin.AndroidX.*", "Xamarin.Google.Guava.ListenableFuture"], "AndroidX-THIRD-PARTY-NOTICES.txt"),
        Xamarin("Kotlin Standard Library", ["Xamarin.Kotlin.StdLib"], "Kotlin.StdLib-THIRD-PARTY-NOTICES.txt"),
        Xamarin("Kotlin Coroutines und Serialization", ["Xamarin.KotlinX.*"], "KotlinX-THIRD-PARTY-NOTICES.txt"),
        Xamarin("JSpecify", ["Xamarin.JSpecify"], "JSpecify-THIRD-PARTY-NOTICES.txt"),
        Xamarin("JetBrains Annotations", ["Xamarin.Jetbrains.Annotations"], "Jetbrains.Annotations-THIRD-PARTY-NOTICES.txt"),
        Xamarin("Dagger", ["Xamarin.Google.Dagger"], "Dagger-THIRD-PARTY-NOTICES.txt"),
        Xamarin("AutoValue Annotations", ["Xamarin.Google.AutoValue.Annotations"], "AutoValue-THIRD-PARTY-NOTICES.txt"),
        Xamarin("Jakarta Inject und javax.inject", ["Xamarin.Jakarta.Inject.InjectApi", "Xamarin.JavaX.Inject"], "Inject-THIRD-PARTY-NOTICES.txt"),

        // The runtime comes from the Android workload's packs, not from a package in the restore graph.
        new(".NET-Laufzeit", MitAndNotices, [], [DotNetLicence, new("THIRD-PARTY-NOTICES.TXT", "DotNet-THIRD-PARTY-NOTICES.TXT")]),
        new(".NET für Android", MitAndNotices, [], [DotNetLicence, new("THIRD-PARTY-NOTICES.TXT", "DotNetAndroid-THIRD-PARTY-NOTICES.TXT")]),
    ];

    /// <summary>The component that ships <paramref name="packageId"/>, or null when none does.</summary>
    public static ThirdPartyComponent? For(string packageId) => Components.FirstOrDefault(c => c.Covers(packageId));

    /// <summary>The document's text, verbatim.</summary>
    /// <exception cref="InvalidOperationException">The resource is missing from the build.</exception>
    public static string Read(LicenceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        using var stream = typeof(ThirdPartyLicences).Assembly.GetManifestResourceStream(ResourcePrefix + document.Resource)
            ?? throw new InvalidOperationException($"The licence text {document.Resource} is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static ThirdPartyComponent Xamarin(string name, IReadOnlyList<string> packages, string notices) =>
        new(name, ApacheAndMit, packages, [XamarinLicence, new("THIRD-PARTY-NOTICES.txt", notices, "THIRD-PARTY-NOTICES.txt")]);
}
