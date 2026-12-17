using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// The file types the Dokumente helper keeps and opens: PDF, raster images and videos, told apart
/// by the last extension of the name the share gives. Anything else (an app, a web page, an
/// Office file, SVG, which can carry script) is never downloaded and never handed to a viewer,
/// so a share cannot push it to whatever app on the phone claims that type.
/// </summary>
public static class DocumentTypes
{
    private static readonly FrozenDictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["pdf"] = "application/pdf",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["png"] = "image/png",
        ["gif"] = "image/gif",
        ["webp"] = "image/webp",
        ["bmp"] = "image/bmp",
        ["heic"] = "image/heic",
        ["heif"] = "image/heif",
        ["mp4"] = "video/mp4",
        ["m4v"] = "video/mp4",
        ["3gp"] = "video/3gpp",
        ["webm"] = "video/webm",
        ["mkv"] = "video/x-matroska",
        ["mov"] = "video/quicktime",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gives the MIME type a viewer is asked to open <paramref name="fileName"/> as, or returns
    /// false when its type is not one the helper keeps.
    /// </summary>
    public static bool TryGetMimeType(string fileName, [MaybeNullWhen(false)] out string mimeType)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return MimeTypes.TryGetValue(Path.GetExtension(fileName).TrimStart('.'), out mimeType);
    }

    /// <summary>True when <paramref name="fileName"/> is a PDF, an image or a video the helper keeps.</summary>
    public static bool IsAllowed(string fileName) => TryGetMimeType(fileName, out _);
}
