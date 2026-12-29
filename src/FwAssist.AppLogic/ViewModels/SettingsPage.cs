namespace FwAssist.AppLogic.ViewModels;

/// <summary>The tabs of Einstellungen, in the order they are shown (#247).</summary>
public enum SettingsPage
{
    /// <summary>SCHRIFTGRÖSSE and DARSTELLUNG.</summary>
    Anzeige,

    /// <summary>The order of the helpers on the overview.</summary>
    Uebersicht,

    /// <summary>Which helpers get an icon of their own on the phone's home screen.</summary>
    Symbole,

    /// <summary>The Kartenpakete.</summary>
    Karten,

    /// <summary>Whether the web app is ready without a network; an installed app has no such page.</summary>
    Status,
}
