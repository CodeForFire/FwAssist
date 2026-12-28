using System.ComponentModel;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.AppLogic.Services;

/// <summary>What the view models say through <see cref="IScreenReader"/>, in one place.</summary>
public static class ScreenReaderExtensions
{
    /// <summary>
    /// Announces <paramref name="text"/> each time <paramref name="property"/> of
    /// <paramref name="source"/> changes to a text it did not have before. Null and empty are not
    /// spoken, but they are remembered, so the same status coming back is said again, and a text
    /// still waiting to be spoken is withdrawn. Without a screen reader nothing is subscribed.
    /// </summary>
    public static void AnnounceChanges(
        this IScreenReader? reader,
        INotifyPropertyChanged source,
        string property,
        Func<string?> text,
        bool atOnce = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(text);
        if (reader is null)
        {
            return;
        }

        var last = text();
        source.PropertyChanged += (_, e) =>
        {
            if (!string.Equals(e.PropertyName, property, StringComparison.Ordinal))
            {
                return;
            }

            var now = text();
            if (string.Equals(now, last, StringComparison.Ordinal))
            {
                return;
            }

            var before = last;
            last = now;
            if (!string.IsNullOrEmpty(now))
            {
                reader.Announce(now, atOnce);
            }
            else if (!string.IsNullOrEmpty(before))
            {
                reader.Withdraw(before);
            }
        };
    }

    /// <summary>
    /// Announces where a Rechner stands after an input changed: what is wrong with a field, each
    /// as "label: reason", or else the result, each line as the screen shows it. Nothing is said
    /// while there is neither, such as with a field still empty.
    /// </summary>
    public static void AnnounceRechner(this IScreenReader? reader, IEnumerable<NumberField> fields, IEnumerable<string> results)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(results);
        if (reader is null)
        {
            return;
        }

        var errors = fields.Where(f => f.Error is not null).Select(f => $"{f.Label}: {f.Error}").ToList();
        var text = string.Join(" ", errors.Count > 0 ? errors : results.Select(r => r + "."));
        if (text.Length > 0)
        {
            reader.Announce(text);
        }
    }
}
