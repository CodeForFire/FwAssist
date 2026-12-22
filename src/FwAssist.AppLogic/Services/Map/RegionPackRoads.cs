using System.Diagnostics.CodeAnalysis;

namespace FwAssist.AppLogic.Services.Map;

/// <summary>
/// The road graph built with a Kartenpaket, <c>&lt;slug&gt;-roads-v&lt;version&gt;.zip</c>: a separate,
/// optional download for routing on the device (lagebuch-geodata FORMAT.md, "The road graph").
/// It is held to the same rules as the pack: only an <c>https</c> <see cref="DownloadUrl"/> is
/// fetched, a body larger than <see cref="SizeBytes"/> is refused, and one whose SHA-256 is not
/// <see cref="Sha256"/> is never unpacked.
/// </summary>
[SuppressMessage("Design", "CA1054", Justification = "Catalogue data, kept as the string it arrived as; RegionPackLibrary parses and checks it before any request.")]
[SuppressMessage("Design", "CA1056", Justification = "Catalogue data, kept as the string it arrived as; RegionPackLibrary parses and checks it before any request.")]
public sealed record RegionPackRoads(string DownloadUrl, long SizeBytes, string Sha256);
