using FwAssist.AppLogic.Licences;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>A component in the LIZENZEN section: its name, its licence and its texts.</summary>
public sealed class LicenceComponentViewModel
{
    public LicenceComponentViewModel(ThirdPartyComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        Name = component.Name;
        Licence = component.Licence;
        Documents = [.. component.Documents.Select(d => new LicenceDocumentViewModel(d))];
    }

    public string Name { get; }

    public string Licence { get; }

    public IReadOnlyList<LicenceDocumentViewModel> Documents { get; }
}
