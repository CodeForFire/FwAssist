using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.LogicalTree;

namespace FwAssist.Helpers.Motorsaege.Ui;

/// <summary>
/// Shows the drawing that <c>Drawings/Motorsaegezeichnungen.axaml</c> keeps under <see cref="Key"/>.
/// The content names a drawing by key and stays free of Avalonia; this control is where the key
/// meets the template, as Kennzeichnungen's <c>PictureImage</c> does for its pictures.
/// </summary>
public sealed class ZeichnungControl : ContentControl
{
    public static readonly StyledProperty<string?> KeyProperty =
        AvaloniaProperty.Register<ZeichnungControl, string?>(nameof(Key));

    public string? Key
    {
        get => GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == KeyProperty)
        {
            Resolve();
        }
    }

    // A template builds the control before it joins the tree, and only the tree can find the
    // view's resources, so the key is resolved again once it is attached.
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        Resolve();
    }

    private void Resolve() =>
        Template = Key is { } key && this.TryFindResource(key, out var found) ? found as IControlTemplate : null;
}
