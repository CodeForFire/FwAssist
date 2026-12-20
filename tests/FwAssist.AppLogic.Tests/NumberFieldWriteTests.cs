using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

// A Rechner's ZURÜCKSETZEN and RÜCKGÄNGIG reach the settings file in one write, so a process killed
// in between cannot bring back half of the old numbers (#230).
public class NumberFieldWriteTests
{
    private readonly RecordingSettings _store = new();
    private readonly RecordingSettings _other = new();

    private static NumberField Field(IHelperSettings settings, string key, Action? changed = null) =>
        new(settings, new NumberFieldRule(key, key, 0m, 100m, "Von 0 bis 100 möglich."), changed ?? (() => { }));

    [Fact]
    public void Typing_saves_each_change_on_its_own()
    {
        var a = Field(_store, "a");

        a.Text = "1";
        a.Text = "12";

        Assert.Equal(["a=1", "a=12"], _store.Writes);
    }

    [Fact]
    public void A_change_to_several_fields_is_one_write_per_store()
    {
        var a = Field(_store, "a");
        var b = Field(_store, "b");
        var c = Field(_other, "c");
        var same = Field(_store, "same");
        a.Text = "1";
        b.Text = "2";
        c.Text = "3";
        same.Text = "4";
        _store.Writes.Clear();
        _other.Writes.Clear();

        NumberField.InOneWrite([a, b, c, same], () =>
        {
            a.Text = string.Empty;
            b.Text = "0";
            c.Text = string.Empty;
            same.Text = "4";
        });

        Assert.Equal(["[a=, b=0]"], _store.Writes);
        Assert.Equal(["[c=]"], _other.Writes);
        Assert.Equal(string.Empty, _store.Get("a"));
        Assert.Equal("0", _store.Get("b"));
        Assert.Equal(string.Empty, _other.Get("c"));
    }

    [Fact]
    public void The_fields_see_every_change_at_once_and_report_it()
    {
        var reported = 0;
        var a = Field(_store, "a", () => reported++);
        a.Text = "1";

        NumberField.InOneWrite([a], () =>
        {
            a.Text = "abc";
            Assert.Equal("Zahl eingeben.", a.Error);
            Assert.Null(a.Value);
        });

        Assert.Equal(2, reported);
    }

    [Fact]
    public void Afterwards_typing_saves_on_its_own_again_and_nothing_is_saved_twice()
    {
        var a = Field(_store, "a");
        NumberField.InOneWrite([a], () => a.Text = "1");
        NumberField.InOneWrite([a], () => { });

        a.Text = "2";

        Assert.Equal(["[a=1]", "a=2"], _store.Writes);
    }

    [Fact]
    public void A_change_that_fails_still_saves_what_it_did()
    {
        var a = Field(_store, "a");

        Assert.Throws<InvalidOperationException>(() => NumberField.InOneWrite([a], () =>
        {
            a.Text = "1";
            throw new InvalidOperationException();
        }));
        a.Text = "2";

        Assert.Equal(["[a=1]", "a=2"], _store.Writes);
    }

    [Fact]
    public void Zuruecksetzen_and_rueckgaengig_are_one_write_each()
    {
        var undo = new ResetUndo(new FakeScreenReader());
        var a = Field(_store, "a", undo.Touched);
        var b = Field(_store, "b", undo.Touched);
        a.Text = "1";
        b.Text = "2";
        _store.Writes.Clear();

        undo.Reset([a, b], () =>
        {
            a.Text = string.Empty;
            b.Text = string.Empty;
        });
        undo.UndoCommand.Execute(null);

        Assert.Equal(["[a=, b=]", "[a=1, b=2]"], _store.Writes);
    }

    [Fact]
    public void In_memory_settings_take_several_keys_at_once()
    {
        var settings = new InMemoryHelperSettings();

        settings.Set([KeyValuePair.Create("a", "1"), KeyValuePair.Create("b", "2")]);

        Assert.Equal("1", settings.Get("a"));
        Assert.Equal("2", settings.Get("b"));
    }

    [Fact]
    public void Every_argument_is_required()
    {
        Assert.Throws<ArgumentNullException>(() => NumberField.InOneWrite(null!, () => { }));
        Assert.Throws<ArgumentNullException>(() => NumberField.InOneWrite([], null!));
        Assert.Throws<ArgumentNullException>(() => new InMemoryHelperSettings().Set(null!));
    }

    private sealed class RecordingSettings : IHelperSettings
    {
        private readonly InMemoryHelperSettings _values = new();

        public List<string> Writes { get; } = [];

        public string? Get(string key) => _values.Get(key);

        public void Set(string key, string value)
        {
            Writes.Add($"{key}={value}");
            _values.Set(key, value);
        }

        public void Set(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            Writes.Add($"[{string.Join(", ", values.Select(v => $"{v.Key}={v.Value}"))}]");
            _values.Set(values);
        }

        public bool TrySetNow(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            Set(values);
            return true;
        }
    }
}
