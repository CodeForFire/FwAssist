using System.Reflection;
using Avalonia.Controls;

namespace FwAssist.Ui.Services;

/// <summary>
/// Reaches the platform object behind <see cref="TopLevel.Screens"/>, which Avalonia keeps private.
/// On Android it listens to the system for display changes, and Avalonia never stops it (12.2.2),
/// so the system holds the Activity it was made for as long as the process lives (#276). The head
/// disposes it with its Activity. Remove this once Avalonia does so itself:
/// https://github.com/AvaloniaUI/Avalonia/issues/23327.
/// </summary>
public static class PlatformScreens
{
    // Type and name are constants here, which is what makes the trimmer keep the field.
    private static readonly FieldInfo? Implementation =
        typeof(Screens).GetField("_iScreenImpl", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>The platform object, or null where <paramref name="topLevel"/> has no screens.</summary>
    public static object? Of(TopLevel? topLevel) =>
        topLevel?.Screens is { } screens ? Implementation?.GetValue(screens) : null;
}
