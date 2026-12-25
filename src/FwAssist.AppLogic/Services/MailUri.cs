using System.Diagnostics.CodeAnalysis;

namespace FwAssist.AppLogic.Services;

/// <summary>
/// The check for an e-mail address from a Wehr's <c>kontakte.json</c>, as <see cref="TelUri"/> is for
/// its numbers. The address becomes a <c>mailto:</c> URI, and a <c>?</c>, <c>&amp;</c>, <c>%</c>,
/// <c>#</c> or line break in it could set a subject, a body or further recipients, so only one plain
/// address passes: ASCII letters, digits and <c>. _ + ' -</c> before the <c>@</c>, a domain of
/// letters, digits and hyphens with at least one dot after it. Internationalised addresses are
/// refused.
/// </summary>
public static class MailUri
{
    /// <summary>The longest address that passes, as RFC 5321 allows for a path.</summary>
    public const int MaxLength = 254;

    private const int MaxLocalLength = 64;
    private const int MaxLabelLength = 63;

    /// <summary>
    /// <paramref name="address"/> as <c>mailto:</c> plus the address; false for anything else, null
    /// and empty included.
    /// </summary>
    public static bool TryCreate(string? address, [NotNullWhen(true)] out Uri? uri)
    {
        uri = null;
        var trimmed = address?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength)
        {
            return false;
        }

        var at = trimmed.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0 || at != trimmed.LastIndexOf('@'))
        {
            return false;
        }

        var local = trimmed[..at];
        var domain = trimmed[(at + 1)..];
        if (!IsLocalPart(local) || !IsDomain(domain))
        {
            return false;
        }

        uri = new Uri("mailto:" + trimmed, UriKind.Absolute);
        return true;
    }

    private static bool IsLocalPart(string local) =>
        local.Length <= MaxLocalLength &&
        local[0] != '.' && local[^1] != '.' &&
        !local.Contains("..", StringComparison.Ordinal) &&
        local.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '+' or '\'' or '-');

    private static bool IsDomain(string domain)
    {
        var labels = domain.Split('.');
        return labels.Length >= 2 && labels.All(label =>
            label.Length is > 0 and <= MaxLabelLength &&
            label[0] != '-' && label[^1] != '-' &&
            label.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));
    }
}
