namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>The Kontaktliste of one Wehr, with the name the screen shows for the Wehr.</summary>
public sealed record WehrKontakte(string WehrId, string Wehr, Kontaktliste Liste);
