using System.Diagnostics.CodeAnalysis;
using Android.Content;
using Android.OS;
using Android.Views.Accessibility;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Speaks through TalkBack, or whichever screen reader is on. Avalonia draws the whole app into
/// one Android view and describes its controls as virtual nodes; it marks none of them but a text
/// box as a live region, so a changed text is never read out by itself. An announcement from the
/// window's own view is.
/// </summary>
internal sealed class AndroidScreenReader : IScreenReader, IDisposable
{
    // Long enough for the next digit of a number being typed, short enough to still belong to it.
    private const long PauseMilliseconds = 700;

    private readonly Context _context;
    private readonly Handler _handler;
    private string? _waiting;

    public AndroidScreenReader(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _handler = new Handler(Looper.MainLooper ?? throw new InvalidOperationException("Android has no main looper."));
    }

    /// <summary>The Activity whose window speaks; set again on every create.</summary>
    public Activity? Activity { get; set; }

    public void Announce(string text, bool atOnce = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_context.GetSystemService(Context.AccessibilityService) is not AccessibilityManager { IsEnabled: true })
        {
            return;
        }

        if (atOnce)
        {
            Speak(text);
            return;
        }

        // The newest text replaces one still waiting, and the wait starts again.
        _waiting = text;
        _handler.RemoveCallbacksAndMessages(null);
        _handler.PostDelayed(SpeakWaiting, PauseMilliseconds);
    }

    public void Withdraw(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.Equals(_waiting, text, StringComparison.Ordinal))
        {
            _waiting = null;
            _handler.RemoveCallbacksAndMessages(null);
        }
    }

    public void Dispose() => _handler.Dispose();

    private void SpeakWaiting()
    {
        if (_waiting is { } text)
        {
            _waiting = null;
            Speak(text);
        }
    }

    [SuppressMessage(
        "Interoperability",
        "CA1422",
        Justification = "Android 16 deprecates announceForAccessibility in favour of live regions, which Avalonia's virtual nodes cannot be given (AvaloniaAccessHelper sets none). It still speaks, and there is no other way to say a change (#129).")]
    private void Speak(string text) => Activity?.Window?.DecorView?.AnnounceForAccessibility(text);
}
