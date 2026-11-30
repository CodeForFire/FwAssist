using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Licences;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// One licence text, folded until it is opened. The text is read on the first opening: the
/// longest run to over 100 KB, and most are never opened.
/// </summary>
public sealed partial class LicenceDocumentViewModel : ObservableObject
{
    private readonly LicenceDocument _document;

    public LicenceDocumentViewModel(LicenceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _document = document;
    }

    public string Title => _document.Title;

    [ObservableProperty]
    private bool _isOpen;

    /// <summary>The text, verbatim; empty until the document is first opened.</summary>
    [ObservableProperty]
    private string _text = string.Empty;

    partial void OnIsOpenChanged(bool value)
    {
        if (value && Text.Length == 0)
        {
            Text = ThirdPartyLicences.Read(_document);
        }
    }
}
