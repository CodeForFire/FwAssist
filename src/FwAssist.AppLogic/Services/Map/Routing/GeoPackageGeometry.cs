using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using FwAssist.Core.Map;

namespace FwAssist.AppLogic.Services.Map.Routing;

/// <summary>
/// Reads a LineString from a GeoPackage geometry blob: <c>GP</c>, a version byte, a flags byte,
/// the 4-byte <c>srs_id</c>, an envelope whose size the flags give, then standard WKB
/// (GeoPackage 1.2, 2.1.3). The blob came from the network, so every length is checked before it
/// is read and anything else is refused.
/// </summary>
public static class GeoPackageGeometry
{
    /// <summary>A way piece between two nodes with more points than this is no way piece.</summary>
    public const int MaxPoints = 10_000;

    private const uint WkbLineString = 2;

    /// <summary>The points of a LineString blob, or false when the blob is anything else or damaged.</summary>
    public static bool TryReadLineString(ReadOnlySpan<byte> blob, [MaybeNullWhen(false)] out IReadOnlyList<GeoPoint> points)
    {
        points = null;
        if (blob.Length < 8 || blob[0] != (byte)'G' || blob[1] != (byte)'P')
        {
            return false;
        }

        var flags = blob[3];
        var envelopeBytes = ((flags >> 1) & 0b111) switch
        {
            0 => 0,
            1 => 32,
            2 or 3 => 48,
            4 => 64,
            _ => -1,
        };

        // An empty geometry, or one of the extended types, is no way.
        if (envelopeBytes < 0 || (flags & 0b1_0000) != 0 || (flags & 0b10_0000) != 0)
        {
            return false;
        }

        var wkb = blob[(8 + Math.Min(envelopeBytes, blob.Length - 8))..];
        if (8 + envelopeBytes > blob.Length || wkb.Length < 9 || wkb[0] > 1)
        {
            return false;
        }

        var little = wkb[0] == 1;
        var type = little ? BinaryPrimitives.ReadUInt32LittleEndian(wkb[1..]) : BinaryPrimitives.ReadUInt32BigEndian(wkb[1..]);

        // ISO WKB: 1000 adds Z, 2000 adds M, 3000 adds both.
        var dimensions = (type / 1000) switch
        {
            0 => 2,
            1 or 2 => 3,
            3 => 4,
            _ => 0,
        };
        var count = little ? BinaryPrimitives.ReadUInt32LittleEndian(wkb[5..]) : BinaryPrimitives.ReadUInt32BigEndian(wkb[5..]);
        if (type % 1000 != WkbLineString || dimensions == 0 || count is < 2 or > MaxPoints
            || wkb.Length - 9 < count * dimensions * sizeof(double))
        {
            return false;
        }

        var read = new GeoPoint[count];
        for (var i = 0; i < count; i++)
        {
            var at = wkb[(9 + (i * dimensions * sizeof(double)))..];
            var x = little ? BinaryPrimitives.ReadDoubleLittleEndian(at) : BinaryPrimitives.ReadDoubleBigEndian(at);
            var y = little ? BinaryPrimitives.ReadDoubleLittleEndian(at[8..]) : BinaryPrimitives.ReadDoubleBigEndian(at[8..]);
            if (GeoPoint.TryCreate(y, x) is not { } point)
            {
                return false;
            }

            read[i] = point;
        }

        points = read;
        return true;
    }
}
