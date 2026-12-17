using System.Diagnostics.CodeAnalysis;

namespace FwAssist.AppLogic.Services;

/// <summary>
/// The check in front of <see cref="IPhoneDialer"/>, as <see cref="HttpUrlValidator"/> is in front
/// of <see cref="IExternalLinks"/>. A <c>tel:</c> URI reaches an intent, and a <c>*</c> or <c>#</c>
/// in it would make a USSD code of the number, so only digits, spaces and one leading <c>+</c> pass.
/// </summary>
public static class TelUri
{
    /// <summary>The most digits a number may have; E.164 allows 15, a national one a few more.</summary>
    public const int MaxDigits = 20;

    /// <summary>
    /// <paramref name="number"/> as <c>tel:</c> plus its digits, spaces left out; false for anything
    /// else, null and empty included.
    /// </summary>
    public static bool TryCreate(string? number, [NotNullWhen(true)] out Uri? uri)
    {
        uri = null;
        var trimmed = number?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        var plus = trimmed[0] == '+';
        var digits = (plus ? trimmed[1..] : trimmed).Replace(" ", string.Empty, StringComparison.Ordinal);
        if (digits.Length == 0 || digits.Length > MaxDigits || !digits.All(char.IsAsciiDigit))
        {
            return false;
        }

        uri = new Uri("tel:" + (plus ? "+" : string.Empty) + digits, UriKind.Absolute);
        return true;
    }
}
