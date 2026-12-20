namespace FwAssist.AppLogic.Services;

/// <summary>
/// Moves values a helper kept in the settings Android backs up into the device-only settings, once
/// they are known to be Einsatz data (#226). The composition root runs it at every start, before any
/// page opens, so nothing waits for its helper to be opened (#237).
/// </summary>
public static class HelperSettingsMigration
{
    /// <summary>
    /// For every key with a value in <paramref name="backedUp"/>: copies it to
    /// <paramref name="deviceOnly"/> unless that already holds a newer one, and blanks it in
    /// <paramref name="backedUp"/> either way. <see cref="IHelperSettings"/> cannot remove a key, and
    /// empty is what a field writes for "nothing typed".
    /// </summary>
    /// <remarks>
    /// The copy is stored before anything is blanked. When it cannot be, nothing is blanked and the
    /// next start tries again: a value left in the backup a little longer beats one that is gone.
    /// </remarks>
    public static void MoveOutOfBackup(IHelperSettings backedUp, IHelperSettings deviceOnly, IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(backedUp);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        ArgumentNullException.ThrowIfNull(keys);
        List<KeyValuePair<string, string>> copies = [];
        List<KeyValuePair<string, string>> blanks = [];
        foreach (var key in keys)
        {
            if (backedUp.Get(key) is not { Length: > 0 } old)
            {
                continue;
            }

            if (deviceOnly.Get(key) is null)
            {
                copies.Add(new(key, old));
            }

            blanks.Add(new(key, string.Empty));
        }

        if (blanks.Count == 0 || (copies.Count > 0 && !deviceOnly.TrySetNow(copies)))
        {
            return;
        }

        backedUp.Set(blanks);
    }
}
