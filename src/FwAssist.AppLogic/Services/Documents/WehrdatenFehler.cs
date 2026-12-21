using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// A Wehrdaten file the last sync refused: the kind's <see cref="WehrdatenArt.Name"/>, and the German
/// message that says where the file is wrong and whether the previous copy stays.
/// </summary>
public sealed record WehrdatenFehler(string Art, string Message);
