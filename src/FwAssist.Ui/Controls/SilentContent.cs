using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.VisualTree;

namespace FwAssist.Ui.Controls;

/// <summary>
/// Content that a screen reader does not meet on its own: the control around it is read by its
/// <c>AutomationProperties.Name</c>, and the texts inside would only say it again (#225).
/// <para>
/// <c>AutomationProperties.AccessibilityView="Raw"</c> does not do this on Android. Avalonia's
/// Android backend builds TalkBack's tree from <see cref="AutomationPeer.GetChildren"/>, which
/// lists every visual child whatever its view, and finds the node under a finger with
/// <c>GetVisualAt</c>, which ignores <c>IsHitTestVisible</c> (checked up to 12.2.1). So this
/// control's peer has no children, and a transparent cover lies over the content: a finger finds
/// the cover, the cover belongs to this control, and this control's peer names the named control
/// around it as its parent, which TalkBack then reads.
/// </para>
/// <para>
/// The control is not hit tested for input, so a tap still reaches the control around it. That
/// control needs a background where the content is drawn: a Button or RadioButton template has
/// one, a drawing gets <c>Transparent</c>.
/// </para>
/// </summary>
public sealed class SilentContent : Control
{
    public static readonly StyledProperty<Control?> ChildProperty =
        AvaloniaProperty.Register<SilentContent, Control?>(nameof(Child));

    private readonly Cover _cover = new();

    static SilentContent()
    {
        AffectsMeasure<SilentContent>(ChildProperty);
    }

    public SilentContent()
    {
        IsHitTestVisible = false;
        VisualChildren.Add(_cover);
    }

    /// <summary>What is shown and not read on its own.</summary>
    [Content]
    public Control? Child
    {
        get => GetValue(ChildProperty);
        set => SetValue(ChildProperty, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SilentContentAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);

        if (change.Property == ChildProperty)
        {
            var (old, now) = change.GetOldAndNewValue<Control?>();
            if (old is not null)
            {
                _ = LogicalChildren.Remove(old);
                _ = VisualChildren.Remove(old);
            }

            if (now is not null)
            {
                LogicalChildren.Add(now);

                // Under the cover, so the cover is what a finger finds.
                VisualChildren.Insert(0, now);
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Child?.Measure(availableSize);
        return Child?.DesiredSize ?? default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new Rect(finalSize));
        _cover.Resize(finalSize);
        return finalSize;
    }

    /// <summary>Nothing to see, only something for a finger to find.</summary>
    private sealed class Cover : Visual
    {
        public void Resize(Size size)
        {
            if (Bounds.Size != size)
            {
                Bounds = new Rect(size);
                InvalidateVisual();
            }
        }

        public override void Render(DrawingContext context) =>
            context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
    }

    private sealed class SilentContentAutomationPeer(SilentContent owner) : ControlAutomationPeer(owner)
    {
        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() => null;

        protected override bool IsContentElementCore() => false;

        protected override bool IsControlElementCore() => false;

        // The named control around the content, not the template part in between, so that Android
        // gives a finger on the content to that control.
        protected override AutomationPeer? GetParentCore()
        {
            var named = Owner.GetVisualAncestors().OfType<Control>()
                .FirstOrDefault(c => !string.IsNullOrWhiteSpace(AutomationProperties.GetName(c)));
            return named is null ? base.GetParentCore() : CreatePeerForElement(named);
        }
    }
}
