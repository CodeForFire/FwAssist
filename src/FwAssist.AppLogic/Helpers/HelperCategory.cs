namespace FwAssist.AppLogic.Helpers;

/// <summary>
/// The topic a helper is listed under on the home screen. The set is closed and lives here, not in
/// a helper, so two helpers name the same group without referencing each other.
/// </summary>
public sealed record HelperCategory
{
    private HelperCategory(string id, string title)
    {
        Id = id;
        Title = title;
    }

    public static HelperCategory Brand { get; } = new("brand", "Brand");

    public static HelperCategory Thl { get; } = new("thl", "THL");

    public static HelperCategory Gefahrgut { get; } = new("gefahrgut", "Gefahrgut / CBRN");

    public static HelperCategory Allgemein { get; } = new("allgemein", "Allgemein");

    /// <summary>Every category there is.</summary>
    public static IReadOnlyList<HelperCategory> All { get; } = [Brand, Thl, Gefahrgut, Allgemein];

    /// <summary>
    /// Stable, lower-case ASCII key. It is stored to remember which groups the user folded, so
    /// changing it unfolds that group on every phone once.
    /// </summary>
    public string Id { get; }

    /// <summary>German heading of the group on the home screen.</summary>
    public string Title { get; }
}
