using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Licences;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// Which version this is, whose project it is, where its source lives, and the licence texts of
/// FwAssist and of everything it ships from others (#42), folded until asked for.
/// </summary>
public sealed partial class AboutViewModel : ObservableObject
{
    public const string PageTitle = "Über FwAssist";

    private readonly IExternalLinks _links;

    public AboutViewModel(IExternalLinks links, string appVersion)
    {
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(appVersion);

        _links = links;
        VersionText = appVersion;
    }

    public string VersionText { get; }

    /// <summary>FwAssist first, then everything the APK ships from others.</summary>
    public IReadOnlyList<LicenceComponentViewModel> Licences { get; } =
        [.. ThirdPartyLicences.Components.Select(c => new LicenceComponentViewModel(c))];

    /// <summary>Whether the LIZENZEN section is unfolded.</summary>
    [ObservableProperty]
    private bool _showLicences;

    public string RepositoryText { get; init; } = "https://www.github.com/codeforfire/FwAssist";

    /// <summary>The Datenschutzerklärung, which Google Play requires to be reachable inside the app.</summary>
    public string PrivacyPolicyText { get; init; } = "https://codeforfire.github.io/fwassist/datenschutz/";

    /// <summary>Why the link did not open, in German; <see langword="null"/> when it did.</summary>
    [ObservableProperty]
    private string? _error;

    /// <summary>Drops a failure from an earlier visit.</summary>
    public void Refresh() => Error = null;

    [RelayCommand]
    private void OpenRepository() => Open(RepositoryText);

    [RelayCommand]
    private void OpenPrivacyPolicy() => Open(PrivacyPolicyText);

    private void Open(string address)
    {
        Error = HttpUrlValidator.TryGetHttpUri(address, out var uri) && _links.TryOpen(uri)
            ? null
            : "Link konnte nicht geöffnet werden.";
    }
}
