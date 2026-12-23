using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Ui.Views;

public partial class SettingsView : UserControl
{
    // What is being dragged in the helper order, and where it would land; -1 when nothing is. The
    // list is either the Bereiche or the helpers of one Bereich, whichever the grip belongs to.
    // Only what the finger is doing right now: the order itself is HelperOrderSection's.
    private ItemsControl? _list;
    private int _from = -1;
    private int _to = -1;
    private double _startY;
    private double[] _heights = [];

    // The finger (or mouse) that picked the row up. A second finger touching another row must
    // neither move nor drop it: every pointer event of another pointer is ignored.
    private int? _pointerId;

    public SettingsView()
    {
        InitializeComponent();

        // Tunnel, so the grip is claimed before the ScrollViewer's scroll gesture sees the press.
        // Moves and the release reach the list that holds the pointer, and bubble up to here.
        HelperOrderGroups.AddHandler(PointerPressedEvent, OnOrderPressed, RoutingStrategies.Tunnel);
        HelperOrderGroups.AddHandler(PointerMovedEvent, OnOrderMoved);
        HelperOrderGroups.AddHandler(PointerReleasedEvent, OnOrderReleased);

        // The question comes when a download ends, and the user may be far down the list then.
        KeepCurrentAsked.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && KeepCurrentAsked.IsVisible)
            {
                Scroller.Offset = Vector.Zero;
            }
        };
    }

    // A new tab starts at its top, not where the last one was scrolled to.
    private void OnPageChanged(object? sender, RoutedEventArgs e) => Scroller.Offset = Vector.Zero;

    private void OnOrderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_from >= 0 || e.Source is not Visual source || !IsOnHandle(source) || ContainerOf(source) is not (ItemsControl list, Control container))
        {
            return;
        }

        var index = list.IndexFromContainer(container);
        var heights = Enumerable.Range(0, list.ItemCount)
            .Select(i => list.ContainerFromIndex(i)?.Bounds.Height ?? 0)
            .ToArray();
        if (index < 0 || heights[index] <= 0)
        {
            return;
        }

        _list = list;
        _from = _to = index;
        _heights = heights;
        _pointerId = e.Pointer.Id;
        if (HelperOrder.DataContext is HelperOrderSection order)
        {
            order.IsDragging = true;
        }

        _startY = e.GetPosition(list).Y;
        container.ZIndex = 1;
        LiftedOf(container)?.Classes.Add("dragging");
        list.PointerCaptureLost += OnOrderCaptureLost;
        e.Pointer.Capture(list);
        e.PreventGestureRecognition();
        e.Handled = true;
    }

    private void OnOrderMoved(object? sender, PointerEventArgs e)
    {
        if (_list is not { } list || !IsDragPointer(e.Pointer))
        {
            return;
        }

        var above = _heights.Take(_from).Sum();
        var below = _heights.Skip(_from + 1).Sum();
        var offset = Math.Clamp(e.GetPosition(list).Y - _startY, -above, below);
        _to = HelperOrderSection.DropPlace(_from, offset, _heights);

        // The picked-up item follows the finger; the items it passed make room for it.
        var lifted = _heights[_from];
        for (var i = 0; i < list.ItemCount; i++)
        {
            if (list.ContainerFromIndex(i) is not { } container)
            {
                continue;
            }

            var shift =
                i == _from ? offset :
                _from < i && i <= _to ? -lifted :
                _to <= i && i < _from ? lifted :
                0;
            container.RenderTransform = new TranslateTransform(0, shift);
        }

        e.Handled = true;
    }

    private void OnOrderReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_list is not { } list || !IsDragPointer(e.Pointer))
        {
            return;
        }

        var (from, to) = (_from, _to);
        EndDrag();
        e.Pointer.Capture(null);
        e.Handled = true;
        if (HelperOrder.DataContext is not HelperOrderSection order)
        {
            return;
        }

        if (list.DataContext is HelperOrderGroup group)
        {
            order.Move(group, from, to);
        }
        else
        {
            order.MoveGroup(from, to);
        }
    }

    // A lost capture cancels the drag.
    private void OnOrderCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (IsDragPointer(e.Pointer))
        {
            EndDrag();
        }
    }

    // Puts every item back where the layout has it.
    private void EndDrag()
    {
        if (_list is not { } list)
        {
            return;
        }

        list.PointerCaptureLost -= OnOrderCaptureLost;
        _list = null;
        _from = _to = -1;
        _heights = [];
        _pointerId = null;
        if (HelperOrder.DataContext is HelperOrderSection order)
        {
            order.IsDragging = false;
        }

        for (var i = 0; i < list.ItemCount; i++)
        {
            if (list.ContainerFromIndex(i) is { } container)
            {
                container.RenderTransform = null;
                container.ZIndex = 0;
                LiftedOf(container)?.Classes.Remove("dragging");
            }
        }
    }

    private bool IsDragPointer(IPointer pointer) => pointer.Id == _pointerId;

    private static bool IsOnHandle(Visual source) =>
        source.GetSelfAndVisualAncestors().OfType<Border>().Any(b => b.Classes.Contains("drag-handle"));

    // The item the grip belongs to, and its list: a helper's row in its Bereich, or a Bereich
    // when the grip is in its heading.
    private static (ItemsControl List, Control Container)? ContainerOf(Visual source)
    {
        foreach (var control in source.GetSelfAndVisualAncestors().OfType<Control>())
        {
            if (control.GetVisualParent() is Panel panel && panel.GetVisualAncestors().OfType<ItemsControl>().FirstOrDefault() is { } list
                && ReferenceEquals(list.ItemsPanelRoot, panel))
            {
                return (list, control);
            }
        }

        return null;
    }

    // What lights up while it is dragged: the Bereich, or the helper's row.
    private static Border? LiftedOf(Control container) =>
        container.GetVisualDescendants().OfType<Border>()
            .FirstOrDefault(b => b.Classes.Contains("order-group") || b.Classes.Contains("order-row"));
}
