using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Services;
using FwAssist.Core;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// One input: the text as typed, kept across a process death, and what it means. An empty field is
/// not an error, it is just not filled in yet.
/// </summary>
public sealed class NumberField : ObservableObject
{
    private readonly IHelperSettings _settings;
    private readonly NumberFieldRule _rule;
    private readonly Action _changed;
    private string _text;
    private bool _held;
    private bool _unsaved;

    public NumberField(IHelperSettings settings, NumberFieldRule rule, Action changed)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(changed);
        _settings = settings;
        _rule = rule;
        _changed = changed;
        _text = settings.Get(rule.Key) ?? rule.Default;
        Evaluate();
    }

    public string Label => _rule.Label;

    /// <summary>Never null: a two-way binding may write null back, and that reads as empty.</summary>
    [AllowNull]
    public string Text
    {
        get
        {
            return _text;
        }

        set
        {
            if (SetProperty(ref _text, value ?? string.Empty))
            {
                if (_held)
                {
                    _unsaved = true;
                }
                else
                {
                    _settings.Set(_rule.Key, _text);
                }

                Evaluate();
                OnPropertyChanged(nameof(Error));
                OnPropertyChanged(nameof(IsValid));
                _changed();
            }
        }
    }

    /// <summary>The German reason this input cannot be used, or <see langword="null"/>.</summary>
    public string? Error { get; private set; }

    /// <summary>The number, or <see langword="null"/> when the field is empty or wrong.</summary>
    public decimal? Value { get; private set; }

    public bool IsValid => Error is null;

    /// <summary>
    /// Runs <paramref name="change"/> on <paramref name="fields"/> and saves what it changed in one
    /// write per store, not one per field. A process killed in between then finds every field as it
    /// was or every field as it is now, never a mix (#230).
    /// </summary>
    public static void InOneWrite(IReadOnlyList<NumberField> fields, Action change)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(change);
        foreach (var field in fields)
        {
            field._held = true;
        }

        try
        {
            change();
        }
        finally
        {
            foreach (var field in fields)
            {
                field._held = false;
            }

            var unsaved = fields.Where(f => f._unsaved).ToList();
            foreach (var store in unsaved.GroupBy(f => f._settings))
            {
                store.Key.Set([.. store.Select(f => KeyValuePair.Create(f._rule.Key, f._text))]);
            }

            foreach (var field in unsaved)
            {
                field._unsaved = false;
            }
        }
    }

    private void Evaluate()
    {
        Value = null;
        Error = null;
        if (string.IsNullOrWhiteSpace(_text))
        {
            return;
        }

        if (!Formatting.TryParseNumber(_text, out var number))
        {
            Error = "Zahl eingeben.";
        }
        else if (number < _rule.Minimum || number > _rule.Maximum)
        {
            Error = _rule.RangeError;
        }
        else
        {
            Value = number;
        }
    }
}

/// <summary>What a <see cref="NumberField"/> accepts. Minimum and maximum are both allowed.</summary>
public sealed record NumberFieldRule(
    string Key,
    string Label,
    decimal Minimum,
    decimal Maximum,
    string RangeError,
    string Default = "");
