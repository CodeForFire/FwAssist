using Android.Content;
using Android.Provider;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Android's "Animationen entfernen", for people whom motion makes ill. Avalonia does not read it,
/// so the shell is told (#129). The setting is the animator duration scale at zero; reading it
/// needs no permission.
/// </summary>
internal static class AndroidMotion
{
    public static bool IsRemoved(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 1 where the device has never set it. ValueAnimator.AreAnimatorsEnabled says the same from API 26; minSdk is 24.
        return Settings.Global.GetFloat(context.ContentResolver, Settings.Global.AnimatorDurationScale, 1f) <= 0f;
    }
}
