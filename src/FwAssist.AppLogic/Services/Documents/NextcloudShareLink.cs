using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// A Nextcloud public share link (<c>https://host/[prefix/][index.php/]s/TOKEN[?path=/Folder]</c>),
/// taken apart so the WebDAV endpoints of the share can be built from it. The link is input from
/// outside the app: https only, a bounded token, and a folder that cannot climb out of the share.
/// </summary>
public sealed partial record NextcloudShareLink
{
    private NextcloudShareLink(string text, Uri baseUri, string token, string rootPath, string host)
    {
        Text = text;
        Base = baseUri;
        Token = token;
        RootPath = rootPath;
        Host = host;
    }

    /// <summary>The link as entered, trimmed. This is what gets persisted.</summary>
    public string Text { get; }

    /// <summary>Scheme, host and path prefix of the Nextcloud installation, ending in <c>/</c>.</summary>
    public Uri Base { get; }

    /// <summary>Upper bound for the link text, as accepted by <see cref="TryParse"/>.</summary>
    public const int MaxLinkLength = 2048;

    private static readonly char[] Surrounding = ['<', '>', '(', ')', '[', ']', '"', '\'', '„', '“', ',', '.', ';'];

    public string Token { get; }

    /// <summary>The folder the share is read from, without leading or trailing <c>/</c>; empty for the share root.</summary>
    public string RootPath { get; }

    /// <summary>The server name, which is what the screen shows instead of the secret token.</summary>
    public string Host { get; }

    /// <summary>The WebDAV root of current servers (<c>public.php/dav/files/TOKEN/</c>).</summary>
    public Uri DavRoot => new(Base, "public.php/dav/files/" + Token + "/" + EscapedRoot());

    /// <summary>The WebDAV root of older servers (<c>public.php/webdav/</c>).</summary>
    public Uri LegacyDavRoot => new(Base, "public.php/webdav/" + EscapedRoot());

    /// <summary>True for a well-formed https share link; <paramref name="link"/> is null otherwise.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out NextcloudShareLink? link)
    {
        link = null;
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLinkLength ||
            !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            uri.UserInfo.Length > 0)
        {
            return false;
        }

        // Uri folds literal "." and ".." segments away, so look at the raw path: a link that has
        // one is rejected, not repaired. Encoded forms are not decoded here; they stay data.
        var rawPath = trimmed.Split('?', '#')[0];
        var segments = Segments(uri.AbsolutePath);
        if (HasDotSegment(rawPath) || !TryFindToken(segments, out var tokenIndex) ||
            !TryReadRoot(uri.Query, out var root))
        {
            return false;
        }

        var prefix = segments.Take(tokenIndex - 1).ToList();
        if (prefix.Count > 0 && string.Equals(prefix[^1], "index.php", StringComparison.Ordinal))
        {
            prefix.RemoveAt(prefix.Count - 1);
        }

        var baseText = uri.GetLeftPart(UriPartial.Authority) + "/" + string.Concat(prefix.Select(s => s + "/"));
        link = new NextcloudShareLink(trimmed, new Uri(baseText), segments[tokenIndex], root, uri.Host);
        return true;
    }

    /// <summary>
    /// Finds the first share link in a longer text, such as what another app shares: the text is
    /// split at whitespace, a token has the quotes and brackets around it stripped, and the first
    /// one <see cref="TryParse"/> accepts wins. Null text, or text over four times
    /// <see cref="MaxLinkLength"/>, finds nothing and is not scanned.
    /// </summary>
    public static bool TryFind(string? text, [NotNullWhen(true)] out NextcloudShareLink? link)
    {
        link = null;
        if (text is null || text.Length > MaxLinkLength * 4)
        {
            return false;
        }

        foreach (var token in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (TryParse(token.Trim(Surrounding), out link))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when <paramref name="other"/> names the same share, whatever its text: <c>…/s/TOKEN</c>,
    /// <c>…/index.php/s/TOKEN</c> and <c>…/s/TOKEN/</c> are one share.
    /// </summary>
    public bool IsSameShare(NextcloudShareLink other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Base == other.Base
            && string.Equals(Token, other.Token, StringComparison.Ordinal)
            && string.Equals(RootPath, other.RootPath, StringComparison.Ordinal);
    }

    // The synthesized member list would print the token and the whole link, which is a secret.
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Host = ").Append(Host);
        return true;
    }

    private static bool TryFindToken(List<string> segments, out int tokenIndex)
    {
        // The token is the one segment after the last "s", and nothing may follow it.
        tokenIndex = segments.Count - 1;
        return tokenIndex >= 1 &&
            string.Equals(segments[tokenIndex - 1], "s", StringComparison.Ordinal) &&
            TokenPattern().IsMatch(segments[tokenIndex]);
    }

    private static bool TryReadRoot(string query, out string root)
    {
        root = string.Empty;
        foreach (var parts in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)))
        {
            if (!string.Equals(parts[0], "path", StringComparison.Ordinal) || parts.Length < 2)
            {
                continue;
            }

            var value = Uri.UnescapeDataString(parts[1].Replace('+', ' ')).Trim('/');
            if (value.Length == 0)
            {
                return true;
            }

            if (value.Contains('\\', StringComparison.Ordinal) ||
                value.Split('/').Any(s => s.Length == 0 || s is "." or ".." || s.Any(char.IsControl)))
            {
                return false;
            }

            root = value;
            return true;
        }

        return true;
    }

    private static List<string> Segments(string absolutePath)
    {
        return absolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    private static bool HasDotSegment(string rawPath)
    {
        var afterHost = rawPath.IndexOf("://", StringComparison.Ordinal) is var i and >= 0 ? rawPath[(i + 3)..] : rawPath;
        return afterHost.Split('/').Any(s => s is "." or "..");
    }

    private string EscapedRoot()
    {
        if (RootPath.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        foreach (var segment in RootPath.Split('/'))
        {
            builder.Append(Uri.EscapeDataString(segment)).Append('/');
        }

        return builder.ToString();
    }

    [GeneratedRegex("^[A-Za-z0-9]{8,64}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TokenPattern();
}
