using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// What the app is not, shown before anything else until it has been confirmed once (#279). The
/// confirmation is kept on this phone only, never in Android's backup, so a restored phone asks
/// again. It is kept with the version of the text it was given for, so a changed text does too.
/// </summary>
public sealed partial class DisclaimerViewModel : ObservableObject
{
    public const string PageTitle = "Wichtiger Hinweis";

    /// <summary>The settings key. It belongs to the shell, not a helper, so it starts with <c>shell</c>.</summary>
    public const string SettingsKey = "shell.disclaimer";

    /// <summary>Raise it when <see cref="Paragraphs"/> changes in substance: everyone is then asked again.</summary>
    public const string TextVersion = "1";

    public const string ConfirmationText = "Ich habe den Hinweis gelesen und bin einverstanden.";

    private readonly IHelperSettings _settings;
    private readonly Action _accepted;

    public DisclaimerViewModel(IHelperSettings settings, Action accepted)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(accepted);
        _settings = settings;
        _accepted = accepted;
    }

    /// <summary>The text, which Info shows too, so it can be read again later.</summary>
    public static IReadOnlyList<string> Paragraphs { get; } =
    [
        "FwAssist ist ein Hilfsmittel für Einsatz, Übung und Ausbildung. Die App ersetzt keine Ausbildung, keine Vorschrift und keine Entscheidung der Einsatzleitung.",
        "Ergebnisse, Karten und Nachschlagetexte können falsch, unvollständig oder veraltet sein. Prüfe sie, bevor du danach handelst.",
        "Vorrang haben immer die Lage vor Ort, die Vorschriften deiner Feuerwehr und die Angaben der Hersteller.",
        "Du nutzt die App auf eigene Verantwortung. Soweit gesetzlich zulässig, haften die Entwickler nicht für Schäden aus der Nutzung.",
    ];

    /// <summary>The checkbox: WEITER works only once it is ticked.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcceptCommand))]
    private bool _isConfirmed;

    /// <summary>Whether the current text has been confirmed on an earlier start.</summary>
    public static bool IsAccepted(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return string.Equals(settings.Get(SettingsKey), TextVersion, StringComparison.Ordinal);
    }

    [RelayCommand(CanExecute = nameof(IsConfirmed))]
    private void Accept()
    {
        _settings.Set(SettingsKey, TextVersion);
        _accepted();
    }
}
