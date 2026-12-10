using System.Diagnostics.CodeAnalysis;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>Reads and keeps a copy of a Nextcloud public share.</summary>
[SuppressMessage("Design", "CA1040", Justification = "Members follow in the next step of the Dokumente helper; the seam exists so the view model can be tested.")]
public interface IShareLibrary
{
}
