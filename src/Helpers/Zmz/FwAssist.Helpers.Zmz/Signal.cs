namespace FwAssist.Helpers.Zmz;

/// <summary>An INSARAG emergency signal, sounded with an air horn.</summary>
/// <param name="Name">Its German name.</param>
/// <param name="Original">Its name in the INSARAG Guidelines.</param>
/// <param name="Muster">The pattern in words.</param>
/// <param name="Bedeutung">What every crew does on hearing it.</param>
/// <param name="Toene">The pattern, sound by sound.</param>
/// <param name="Wiederholt">Whether it is repeated until the site is clear.</param>
public sealed record Signal(string Name, string Original, string Muster, string Bedeutung, IReadOnlyList<Ton> Toene, bool Wiederholt);
