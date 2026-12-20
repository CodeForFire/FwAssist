using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.Tests;

public sealed class HelperSettingsMigrationTests
{
    private readonly CountingSettings _backedUp = new();
    private readonly CountingSettings _deviceOnly = new();

    [Fact]
    public void An_old_value_moves_to_the_phone_and_is_blanked_in_the_backup()
    {
        _backedUp.Set("a", "12");

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, ["a"]);

        Assert.Equal("12", _deviceOnly.Get("a"));
        Assert.Equal(string.Empty, _backedUp.Get("a"));
    }

    [Fact]
    public void A_value_already_on_the_phone_is_newer_and_wins()
    {
        _backedUp.Set("a", "12");
        _deviceOnly.Set("a", string.Empty);
        _backedUp.Set("b", "7");
        _deviceOnly.Set("b", "9");

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, ["a", "b"]);

        Assert.Equal(string.Empty, _deviceOnly.Get("a"));
        Assert.Equal("9", _deviceOnly.Get("b"));
        Assert.Equal(string.Empty, _backedUp.Get("a"));
        Assert.Equal(string.Empty, _backedUp.Get("b"));
    }

    [Fact]
    public void Nothing_in_the_backup_writes_nothing_and_other_keys_stay()
    {
        _backedUp.Set("a", string.Empty);
        _backedUp.Set("choice", "Holz");
        var before = _backedUp.Writes;

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, ["a", "missing"]);

        Assert.Equal(before, _backedUp.Writes);
        Assert.Equal(0, _deviceOnly.Writes);
        Assert.Null(_deviceOnly.Get("a"));
        Assert.Null(_deviceOnly.Get("missing"));
        Assert.Null(_backedUp.Get("missing"));
        Assert.Equal("Holz", _backedUp.Get("choice"));
    }

    // It runs at every start, on the UI thread: a value already on the phone is not written again.
    [Fact]
    public void A_value_already_on_the_phone_is_not_written_again()
    {
        _backedUp.Set("a", "12");
        _deviceOnly.Set("a", "9");
        var before = _deviceOnly.Writes;

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, ["a"]);

        Assert.Equal(before, _deviceOnly.Writes);
        Assert.Equal(string.Empty, _backedUp.Get("a"));
    }

    // Android's Apply reports no failure, so the move used to blank the backup even when the copy
    // never arrived, and the value was gone for good (#237).
    [Fact]
    public void A_copy_the_phone_cannot_store_leaves_the_backup_for_the_next_start()
    {
        var refusing = new RefusingSettings();
        _backedUp.Set("a", "12");
        _backedUp.Set("b", "7");

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, refusing, ["a", "b"]);

        Assert.Equal("12", _backedUp.Get("a"));
        Assert.Equal("7", _backedUp.Get("b"));

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, ["a", "b"]);

        Assert.Equal("12", _deviceOnly.Get("a"));
        Assert.Equal(string.Empty, _backedUp.Get("a"));
    }

    [Fact]
    public void Every_argument_is_required()
    {
        Assert.Throws<ArgumentNullException>(() => HelperSettingsMigration.MoveOutOfBackup(null!, _deviceOnly, []));
        Assert.Throws<ArgumentNullException>(() => HelperSettingsMigration.MoveOutOfBackup(_backedUp, null!, []));
        Assert.Throws<ArgumentNullException>(() => HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, null!));
    }

    /// <summary>Settings that count every write, of any kind.</summary>
    private sealed class CountingSettings : IHelperSettings
    {
        private readonly InMemoryHelperSettings _values = new();

        public int Writes { get; private set; }

        public string? Get(string key) => _values.Get(key);

        public void Set(string key, string value)
        {
            Writes++;
            _values.Set(key, value);
        }

        public void Set(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            Writes++;
            _values.Set(values);
        }

        public bool TrySetNow(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            Writes++;
            return _values.TrySetNow(values);
        }
    }

    /// <summary>A store whose disk write fails: it keeps nothing and says so.</summary>
    private sealed class RefusingSettings : IHelperSettings
    {
        public string? Get(string key) => null;

        public void Set(string key, string value)
        {
            // Lost, as an Apply that fails on disk would lose it.
        }

        public void Set(IReadOnlyList<KeyValuePair<string, string>> values)
        {
            // Lost, as above.
        }

        public bool TrySetNow(IReadOnlyList<KeyValuePair<string, string>> values) => false;
    }
}
