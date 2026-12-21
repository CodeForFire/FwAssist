using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.LogicalTree;

namespace FwAssist.Ui.Controls;

/// <summary>
/// Shows the drawing that the helper's view keeps among its resources under <see cref="Key"/>, as
/// Motorsäge's <c>Drawings/Motorsaegezeichnungen.axaml</c>. The content names a drawing by key
/// (<c>ReferenzZeichnung</c>) and stays free of Avalonia; this control is where the key meets the
/// template, as Kennzeichnungen's <c>PictureImage</c> does for its pictures.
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
