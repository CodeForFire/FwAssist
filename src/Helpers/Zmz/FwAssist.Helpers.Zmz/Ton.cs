namespace FwAssist.Helpers.Zmz;

/// <summary>One sound of an INSARAG signal: short or long.</summary>
public sealed record Ton(bool IsLang)
{
    public static Ton Kurz { get; } = new(false);

    public static Ton Lang { get; } = new(true);

    /// <summary>One second short, three seconds long.</summary>
    public TimeSpan Dauer => TimeSpan.FromSeconds(IsLang ? 3 : 1);
}
