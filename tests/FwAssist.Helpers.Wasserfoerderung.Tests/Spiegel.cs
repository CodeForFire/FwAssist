using System.Collections;
using System.ComponentModel;
using System.Reflection;
using CommunityToolkit.Mvvm.Input;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>
/// What a page bound to a view model would show: each value as it was when the view model last said
/// that it changed. A value that changed without a word stays old here, as it would on screen.
/// </summary>
internal sealed class Spiegel
{
    private readonly object _quelle;
    private readonly Dictionary<PropertyInfo, string> _gezeigt = [];
    private readonly Dictionary<PropertyInfo, bool> _knoepfe = [];

    /// <param name="quelle">The view model.</param>
    /// <param name="ungebunden">Its properties no view binds to, which may change in silence.</param>
    public Spiegel(INotifyPropertyChanged quelle, params string[] ungebunden)
    {
        _quelle = quelle;
        foreach (var p in quelle.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => !ungebunden.Contains(p.Name)))
        {
            if (typeof(IRelayCommand).IsAssignableFrom(p.PropertyType))
            {
                var befehl = Assert.IsAssignableFrom<IRelayCommand>(p.GetValue(quelle));
                _knoepfe[p] = befehl.CanExecute(null);
                befehl.CanExecuteChanged += (_, _) => _knoepfe[p] = befehl.CanExecute(null);
            }
            else if (!typeof(Task).IsAssignableFrom(p.PropertyType))
            {
                _gezeigt[p] = Text(p.GetValue(quelle));
            }
        }

        quelle.PropertyChanged += (_, e) =>
        {
            foreach (var p in _gezeigt.Keys.Where(p => p.Name == e.PropertyName).ToList())
            {
                _gezeigt[p] = Text(p.GetValue(quelle));
            }
        };
    }

    /// <summary>The page shows what the view model holds.</summary>
    public void Pruefe()
    {
        foreach (var (p, gezeigt) in _gezeigt)
        {
            var ist = Text(p.GetValue(_quelle));
            Assert.True(ist == gezeigt, $"{_quelle.GetType().Name}.{p.Name} shows \"{gezeigt}\" and is \"{ist}\".");
        }

        foreach (var (p, moeglich) in _knoepfe)
        {
            var befehl = Assert.IsAssignableFrom<IRelayCommand>(p.GetValue(_quelle));
            Assert.True(befehl.CanExecute(null) == moeglich, $"{_quelle.GetType().Name}.{p.Name} still looks {(moeglich ? "enabled" : "disabled")}.");
        }
    }

    private static string Text(object? wert) => wert switch
    {
        null => "null",
        string s => s,
        IEnumerable liste => string.Join('\n', liste.Cast<object?>().Select(Text)),
        _ => wert.ToString() ?? string.Empty,
    };
}
