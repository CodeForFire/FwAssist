using FwAssist.AppLogic.Services.Documents;

using ZXing;
using ZXing.QrCode;

namespace FwAssist.AppLogic.Tests;

public class QrFrameDecoderTests
{
    private const string Link = "https://cloud.example.de/s/AbCdEfGh12345";

    [Fact]
    public void Reads_a_share_link_from_a_frame()
    {
        var frame = Frame(Link, 300);

        Assert.True(QrFrameDecoder.TryDecode(frame.Pixels, frame.Width, frame.Height, frame.Width, out var text));
        Assert.Equal(Link, text);
    }

    [Fact]
    public void Reads_a_code_rotated_by_90_degrees()
    {
        var frame = Rotated(Frame(Link, 300));

        Assert.True(QrFrameDecoder.TryDecode(frame.Pixels, frame.Width, frame.Height, frame.Width, out var text));
        Assert.Equal(Link, text);
    }

    [Fact]
    public void Reads_a_frame_with_row_padding()
    {
        var frame = Frame(Link, 300);
        const int padding = 28;
        var stride = frame.Width + padding;
        var padded = new byte[stride * frame.Height];
        Array.Fill(padded, (byte)0x40);
        for (var y = 0; y < frame.Height; y++)
        {
            Array.Copy(frame.Pixels, y * frame.Width, padded, y * stride, frame.Width);
        }

        Assert.True(QrFrameDecoder.TryDecode(padded, frame.Width, frame.Height, stride, out var text));
        Assert.Equal(Link, text);
    }

    [Fact]
    public void Reads_a_frame_whose_last_row_has_no_padding()
    {
        var frame = Frame(Link, 300);
        const int padding = 28;
        var stride = frame.Width + padding;
        var padded = new byte[(stride * (frame.Height - 1)) + frame.Width];
        Array.Fill(padded, (byte)0x40);
        for (var y = 0; y < frame.Height; y++)
        {
            Array.Copy(frame.Pixels, y * frame.Width, padded, y * stride, frame.Width);
        }

        Assert.True(QrFrameDecoder.TryDecode(padded, frame.Width, frame.Height, stride, out var text));
        Assert.Equal(Link, text);
    }

    [Fact]
    public void A_frame_without_a_code_reads_nothing()
    {
        var pixels = new byte[200 * 200];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)((i * 31) % 251);
        }

        Assert.False(QrFrameDecoder.TryDecode(pixels, 200, 200, 200, out var text));
        Assert.Null(text);
    }

    [Fact]
    public void A_text_over_the_link_cap_is_not_returned()
    {
        var long_ = "https://cloud.example.de/s/" + new string('a', NextcloudShareLink.MaxLinkLength);
        var frame = Frame(long_, 900);

        Assert.False(QrFrameDecoder.TryDecode(frame.Pixels, frame.Width, frame.Height, frame.Width, out var text));
        Assert.Null(text);
    }

    [Fact]
    public void A_buffer_too_small_for_its_size_is_refused()
    {
        var pixels = new byte[(100 * 99) + 99];

        Assert.Throws<ArgumentException>(() => QrFrameDecoder.TryDecode(pixels, 100, 100, 100, out _));
    }

    [Fact]
    public void A_stride_narrower_than_the_width_is_refused()
    {
        var pixels = new byte[100 * 100];

        Assert.Throws<ArgumentException>(() => QrFrameDecoder.TryDecode(pixels, 100, 100, 99, out _));
    }

    [Fact]
    public void A_frame_too_large_to_hold_is_refused()
    {
        var pixels = new byte[16];

        Assert.Throws<ArgumentException>(() => QrFrameDecoder.TryDecode(pixels, 1, 1_500_000_000, 100_000, out _));
    }

    private static (byte[] Pixels, int Width, int Height) Frame(string content, int size)
    {
        var writer = new QRCodeWriter();
        var matrix = writer.encode(content, BarcodeFormat.QR_CODE, size, size);
        var pixels = new byte[matrix.Width * matrix.Height];
        for (var y = 0; y < matrix.Height; y++)
        {
            for (var x = 0; x < matrix.Width; x++)
            {
                pixels[(y * matrix.Width) + x] = matrix[x, y] ? (byte)0 : (byte)255;
            }
        }

        return (pixels, matrix.Width, matrix.Height);
    }

    private static (byte[] Pixels, int Width, int Height) Rotated((byte[] Pixels, int Width, int Height) frame)
    {
        var rotated = new byte[frame.Pixels.Length];
        for (var y = 0; y < frame.Height; y++)
        {
            for (var x = 0; x < frame.Width; x++)
            {
                rotated[(x * frame.Height) + (frame.Height - 1 - y)] = frame.Pixels[(y * frame.Width) + x];
            }
        }

        return (rotated, frame.Height, frame.Width);
    }
}
