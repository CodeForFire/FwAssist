namespace FwAssist.AppLogic.Licences;

/// <summary>
/// Something the app ships, with the licence it comes under and the texts that licence asks to be
/// passed on.
/// </summary>
/// <param name="Name">What it is, in German where it is not a name.</param>
/// <param name="Licence">The licence, by its own name.</param>
/// <param name="Packages">
/// The NuGet package ids it arrives in; an id ending in <c>.*</c> stands for every package under
/// that prefix, so a new AndroidX library is covered without an entry of its own.
/// </param>
/// <param name="Documents">The licence and notice texts, verbatim.</param>
public sealed record ThirdPartyComponent(
    string Name,
    string Licence,
    IReadOnlyList<string> Packages,
    IReadOnlyList<LicenceDocument> Documents)
{
    /// <summary>Whether <paramref name="packageId"/> is one of <see cref="Packages"/>.</summary>
    public bool Covers(string packageId)
    {
        ArgumentNullException.ThrowIfNull(packageId);
        return Packages.Any(p => p.EndsWith(".*", StringComparison.Ordinal)
            ? packageId.StartsWith(p[..^1], StringComparison.Ordinal)
            : string.Equals(p, packageId, StringComparison.Ordinal));
    }
}
