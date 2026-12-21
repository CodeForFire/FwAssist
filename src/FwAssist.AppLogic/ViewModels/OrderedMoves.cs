using System.Collections.ObjectModel;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>Puts an observable list in a wanted order by moving its items, never rebuilding it.</summary>
internal static class OrderedMoves
{
    /// <summary>
    /// Moves each item of <paramref name="wanted"/> to its place in <paramref name="items"/>. Moving
    /// rather than rebuilding keeps the views on the items, so a folded group stays folded.
    /// </summary>
    public static void Reorder<T>(ObservableCollection<T> items, IReadOnlyList<T> wanted)
    {
        for (var place = 0; place < wanted.Count; place++)
        {
            var from = items.IndexOf(wanted[place]);
            if (from >= 0 && from != place)
            {
                items.Move(from, place);
            }
        }
    }
}
