using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.Tests;

public sealed class HelperSettingsMigrationTests
{
    private readonly InMemoryHelperSettings _backedUp = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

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

        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, ["a", "missing"]);

        Assert.Null(_deviceOnly.Get("a"));
        Assert.Null(_deviceOnly.Get("missing"));
        Assert.Null(_backedUp.Get("missing"));
        Assert.Equal("Holz", _backedUp.Get("choice"));
    }

    [Fact]
    public void Every_argument_is_required()
    {
        Assert.Throws<ArgumentNullException>(() => HelperSettingsMigration.MoveOutOfBackup(null!, _deviceOnly, []));
        Assert.Throws<ArgumentNullException>(() => HelperSettingsMigration.MoveOutOfBackup(_backedUp, null!, []));
        Assert.Throws<ArgumentNullException>(() => HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, null!));
    }
}
