using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Tuis;

/// <summary>
/// One field of the BEREITHALTEN form with its tick. Every change is written at once, so a process
/// death between two keystrokes loses nothing. The store is the device-only one: what a crew types
/// at an Einsatz never reaches Android's backup (#205).
/// </summary>
public sealed partial class AngabeFeld : ObservableObject
{
    /// <summary>The most characters a field keeps; the view's MaxLength says the same.</summary>
    public const int MaxLength = 200;

    private const string Erledigt = "1";

    private readonly IHelperSettings _store;
    private readonly string _textKey;
    private readonly string _hakenKey;

    private AngabeFeld(Angabe angabe, IHelperSettings store, string text, bool durchgegeben)
    {
        Angabe = angabe;
        _store = store;
        _textKey = TextKey(angabe);
        _hakenKey = HakenKey(angabe);
        _text = text;
        _durchgegeben = durchgegeben;
    }

    public Angabe Angabe { get; }

    public string Label => Tuisinhalte.Label(Angabe);

    /// <summary>The label as the page shows it, upper case like every label above a field.</summary>
    public string Ueberschrift => Label.ToUpper(CultureInfo.GetCultureInfo("de-DE"));

    /// <summary>The tick's screen reader name.</summary>
    public string HakenName => Label + " durchgegeben";

    /// <summary>Whether the field opens the digit keypad.</summary>
    public bool IsZiffern => Tuisinhalte.IsZiffern(Angabe);

    /// <summary>What was typed, at most <see cref="MaxLength"/> characters.</summary>
    [ObservableProperty]
    private string _text;

    /// <summary>Ticked once the item has been passed on.</summary>
    [ObservableProperty]
    private bool _durchgegeben;

    /// <summary>The field as it was stored, or empty when nothing was.</summary>
    public static AngabeFeld Rehydrate(Angabe angabe, IHelperSettings store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return new AngabeFeld(
            angabe,
            store,
            Cap(store.Get(TextKey(angabe)) ?? string.Empty),
            string.Equals(store.Get(HakenKey(angabe)), Erledigt, StringComparison.Ordinal));
    }

    internal static string TextKey(Angabe angabe) => TuisModule.HelperId + ".angabe." + angabe;

    internal static string HakenKey(Angabe angabe) => TuisModule.HelperId + ".haken." + angabe;

    /// <summary>Empties the field and clears its tick, in the store too.</summary>
    internal void Leeren()
    {
        Text = string.Empty;
        Durchgegeben = false;
    }

    /// <summary>
    /// Cuts <paramref name="text"/> to <see cref="MaxLength"/> UTF-16 units without splitting a
    /// surrogate pair: a lone high surrogate at the end, left by this cut or by the TextBox's own
    /// MaxLength, is dropped rather than stored as invalid text.
    /// </summary>
    internal static string Cap(string text)
    {
        var capped = text.Length > MaxLength ? text[..MaxLength] : text;
        return capped.Length > 0 && char.IsHighSurrogate(capped[^1]) ? capped[..^1] : capped;
    }

    partial void OnTextChanged(string value)
    {
        var capped = Cap(value);
        if (capped.Length != value.Length)
        {
            Text = capped;
            return;
        }

        _store.Set(_textKey, value);

        // A tick belongs to what was passed on. A corrected value has not been, so its tick goes.
        Durchgegeben = false;
    }

    partial void OnDurchgegebenChanged(bool value) => _store.Set(_hakenKey, value ? Erledigt : string.Empty);
}
