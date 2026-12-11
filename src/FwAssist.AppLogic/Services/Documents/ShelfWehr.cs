namespace FwAssist.AppLogic.Services.Documents;

/// <summary>One Wehr on the shelf: its folder id (see <see cref="ShareShelf"/>) and what the phone holds of it.</summary>
public sealed record ShelfWehr(string Id, ShareIndex Index);
