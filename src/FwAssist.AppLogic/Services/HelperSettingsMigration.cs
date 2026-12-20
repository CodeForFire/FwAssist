namespace FwAssist.AppLogic.Services;

/// <summary>
/// Moves values a helper kept in the settings Android backs up into the device-only settings, once
/// they are known to be Einsatz data (#226).
/// </summary>
public static class HelperSettingsMigration
{
    /// <summary>
    /// For every key with a value in <paramref name="backedUp"/>: copies it to
    /// <paramref name="deviceOnly"/> unless that already holds a newer one, and blanks it in
    /// <paramref name="backedUp"/> either way. <see cref="IHelperSettings"/> cannot remove a key, and
    /// empty is what a field writes for "nothing typed".
    /// </summary>
    public static void MoveOutOfBackup(IHelperSettings backedUp, IHelperSettings deviceOnly, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(backedUp);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        ArgumentNullException.ThrowIfNull(keys);
        foreach (var key in keys)
        {
            if (backedUp.Get(key) is not { Length: > 0 } old)
            {
                continue;
            }

            if (deviceOnly.Get(key) is null)
            {
                deviceOnly.Set(key, old);
            }

            backedUp.Set(key, string.Empty);
        }
    }
}
