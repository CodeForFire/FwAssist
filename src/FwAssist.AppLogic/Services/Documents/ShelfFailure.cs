namespace FwAssist.AppLogic.Services.Documents;

/// <summary>A Wehr that could not be updated, by its shown name (<see cref="ShelfNames"/>); <paramref name="Message"/> is German and shown as it is.</summary>
public sealed record ShelfFailure(string Name, string Message);
