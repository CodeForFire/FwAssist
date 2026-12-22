# Licence texts shipped in the app

The about page's LIZENZEN section (#42) shows these files verbatim. Each is a byte-for-byte copy of
its origin; git normalises the line endings to LF. Do not edit them: replace them from the origin.

| File | Origin |
|---|---|
| `Avalonia-licence.md` | `licence.md` of [AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia); the packages carry no licence file |
| `MicroCom-LICENSE` | `LICENSE` of [kekekeks/MicroCom](https://github.com/kekekeks/MicroCom); the package carries no licence file |
| `CommunityToolkit.Mvvm-License.md`, `CommunityToolkit.Mvvm-ThirdPartyNotices.txt` | NuGet package `CommunityToolkit.Mvvm` |
| `ZXing.Net-LICENSE.txt` | `COPYING` of [micjahn/ZXing.Net](https://github.com/micjahn/ZXing.Net); the package carries no licence file, only the SPDX expression Apache-2.0 |
| `Microsoft.Data.Sqlite-LICENSE.txt` | `LICENSE.txt` of [dotnet/efcore](https://github.com/dotnet/efcore), where Microsoft.Data.Sqlite lives; the packages carry no licence file, only the SPDX expression MIT |
| `SQLitePCLRaw-LICENSE.TXT` | `LICENSE.TXT` of [ericsink/SQLitePCL.raw](https://github.com/ericsink/SQLitePCL.raw); the packages carry no licence file, only the SPDX expression Apache-2.0 |
| `SQLite-copyright.txt` | the section "SQLite Is Public Domain" of [sqlite.org/copyright.html](https://sqlite.org/copyright.html), as plain text without its markup; the `SQLite` package's own `LICENSE.txt` only points there |
| `libphonenumber-csharp-LICENSE.txt` | `LICENSE` of [twcclegg/libphonenumber-csharp](https://github.com/twcclegg/libphonenumber-csharp); the package carries no licence file, only the SPDX expression Apache-2.0 |
| `SkiaSharp-LICENSE.txt` | NuGet packages `SkiaSharp`, `HarfBuzzSharp` and their `NativeAssets` (identical) |
| `SkiaSharp-THIRD-PARTY-NOTICES.txt` | NuGet packages `SkiaSharp.NativeAssets.Android` and `HarfBuzzSharp.NativeAssets.Android` (identical) |
| `Xamarin-LICENSE.md` | every `Xamarin.*` NuGet package (identical) |
| `AndroidX-THIRD-PARTY-NOTICES.txt` | NuGet packages `Xamarin.AndroidX.*` (except `Camera.Core`) and `Xamarin.Google.Guava.ListenableFuture` |
| `CameraX.Core-THIRD-PARTY-NOTICES.txt` | NuGet package `Xamarin.AndroidX.Camera.Core`: the AndroidX notices plus a BSD-3-Clause section, whose two quotation marks are U+FFFD in the package's own file and are kept that way |
| `Kotlin.StdLib-THIRD-PARTY-NOTICES.txt` | NuGet package `Xamarin.Kotlin.StdLib` |
| `KotlinX-THIRD-PARTY-NOTICES.txt` | NuGet packages `Xamarin.KotlinX.*` |
| `JSpecify-THIRD-PARTY-NOTICES.txt` | NuGet package `Xamarin.JSpecify` |
| `Jetbrains.Annotations-THIRD-PARTY-NOTICES.txt` | NuGet package `Xamarin.Jetbrains.Annotations` |
| `Dagger-THIRD-PARTY-NOTICES.txt` | NuGet package `Xamarin.Google.Dagger` (through CameraX's `Camera.Camera2`) |
| `AutoValue-THIRD-PARTY-NOTICES.txt` | NuGet package `Xamarin.Google.AutoValue.Annotations` (through CameraX) |
| `Inject-THIRD-PARTY-NOTICES.txt` | NuGet packages `Xamarin.Jakarta.Inject.InjectApi` and `Xamarin.JavaX.Inject` (identical; through Dagger) |
| `DotNet-LICENSE.TXT` | workload packs `Microsoft.NETCore.App.Runtime.Mono.android-*` and `Microsoft.Android.Runtime.*` (identical) |
| `DotNet-THIRD-PARTY-NOTICES.TXT` | workload pack `Microsoft.NETCore.App.Runtime.Mono.android-*` |
| `DotNetAndroid-THIRD-PARTY-NOTICES.TXT` | workload pack `Microsoft.Android.Runtime.*` |

FwAssist's own `LICENSE` and the fonts' `src/FwAssist.Ui/Assets/Fonts/OFL.txt` are embedded from
where they live, not copied here.

`ThirdPartyLicencesTests` compares every file that comes from a NuGet package with that package's
copy whenever the package is restored, as it is in CI. When a Dependabot bump changes a text, that
test names the file: copy the new version over it. The workload packs and the repositories above
are not checked; refresh those by hand when the .NET SDK or Avalonia moves a major version.
