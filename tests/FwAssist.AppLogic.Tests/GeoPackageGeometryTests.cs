using System.Buffers.Binary;
using FwAssist.AppLogic.Services.Map.Routing;
using FwAssist.Core.Map;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class GeoPackageGeometryTests
{
    private static readonly GeoPoint[] Course = [RoadFixtures.At(0, 0), RoadFixtures.At(50, 10), RoadFixtures.At(100, 0)];

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 4)]
    public void A_linestring_is_read_in_either_byte_order_after_any_envelope(bool littleEndian, int envelope)
    {
        Assert.True(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(Course, littleEndian, envelope), out var points));

        Assert.Equal(Course, points);
    }

    [Theory]
    [InlineData(1002u, 3)]
    [InlineData(2002u, 3)]
    [InlineData(3002u, 4)]
    public void A_linestring_with_heights_or_measures_keeps_its_position(uint type, int dimensions)
    {
        Assert.True(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(Course, type: type, dimensions: dimensions), out var points));

        Assert.Equal(Course, points);
    }

    [Fact]
    public void A_point_is_no_way() =>
        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString([Course[0]], type: 1), out _));

    [Fact]
    public void A_linestring_of_one_point_is_no_way() =>
        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString([Course[0]]), out _));

    [Fact]
    public void A_blob_without_the_geopackage_magic_is_refused()
    {
        var blob = RoadFixtures.LineString(Course);
        blob[0] = (byte)'X';

        Assert.False(GeoPackageGeometry.TryReadLineString(blob, out _));
    }

    [Fact]
    public void An_empty_geometry_is_refused()
    {
        var blob = RoadFixtures.LineString(Course);
        blob[3] |= 0b1_0000;

        Assert.False(GeoPackageGeometry.TryReadLineString(blob, out _));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    [InlineData(20)]
    public void A_blob_cut_short_is_refused(int missing)
    {
        var blob = RoadFixtures.LineString(Course);

        Assert.False(GeoPackageGeometry.TryReadLineString(blob.AsSpan(0, blob.Length - missing), out _));
    }

    // A count that claims more points than the blob holds must not be read past its end.
    [Theory]
    [InlineData(4u)]
    [InlineData(uint.MaxValue)]
    public void A_point_count_larger_than_the_blob_is_refused(uint count)
    {
        var blob = RoadFixtures.LineString(Course);
        BinaryPrimitives.WriteUInt32LittleEndian(blob.AsSpan(8 + 5), count);

        Assert.False(GeoPackageGeometry.TryReadLineString(blob, out _));
    }

    [Fact]
    public void A_linestring_with_more_points_than_the_cap_is_refused()
    {
        var many = Enumerable.Range(0, GeoPackageGeometry.MaxPoints + 1).Select(i => RoadFixtures.At(i * 0.01, 0)).ToList();

        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(many), out _));
    }

    [Fact]
    public void A_coordinate_off_the_globe_is_refused()
    {
        var blob = RoadFixtures.LineString(Course);
        BinaryPrimitives.WriteDoubleLittleEndian(blob.AsSpan(8 + 9 + 8), 91);

        Assert.False(GeoPackageGeometry.TryReadLineString(blob, out _));
    }

    [Fact]
    public void An_envelope_larger_than_the_blob_is_refused() =>
        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(Course, envelopeCode: 4).AsSpan(0, 40), out _));

    [Fact]
    public void A_blob_of_the_header_alone_is_refused() =>
        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(Course).AsSpan(0, 8), out _));

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void An_envelope_code_the_standard_does_not_know_is_refused(int code)
    {
        var blob = RoadFixtures.LineString(Course, envelopeCode: 4);
        blob[3] = (byte)(1 | (code << 1));

        Assert.False(GeoPackageGeometry.TryReadLineString(blob, out _));
    }

    [Fact]
    public void A_linestring_of_a_dimension_wkb_does_not_know_is_refused() =>
        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(Course, type: 5002, dimensions: 2), out _));

    [Fact]
    public void A_linestring_of_exactly_the_cap_is_read()
    {
        var many = Enumerable.Range(0, GeoPackageGeometry.MaxPoints).Select(i => RoadFixtures.At(i * 0.01, 0)).ToList();

        Assert.True(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(many), out var points));
        Assert.Equal(GeoPackageGeometry.MaxPoints, points.Count);
    }

    [Fact]
    public void An_envelope_that_fills_the_blob_exactly_leaves_no_wkb_and_is_refused() =>
        Assert.False(GeoPackageGeometry.TryReadLineString(RoadFixtures.LineString(Course, envelopeCode: 1).AsSpan(0, 8 + 32), out _));
}
