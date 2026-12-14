using System.Buffers;

using FwAssist.AppLogic.Services.Documents;

using ZXing;
using ZXing.Common;
using ZXing.Datamatrix;
using ZXing.OneD;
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

    [Fact]
    public void A_small_code_in_a_camera_sized_frame_is_read_wherever_it_sits()
    {
        // Two pixels a module in a 1280x720 frame: without TRY_HARDER ZXing steps over rows and misses
        // the finder patterns at some of these positions.
        var code = new QRCodeWriter().encode(Link, BarcodeFormat.QR_CODE, 0, 0, new Dictionary<EncodeHintType, object> { [EncodeHintType.MARGIN] = 0 });
        const int width = 1280;
        const int height = 720;
        for (var offset = 0; offset < 40; offset++)
        {
            var pixels = new byte[width * height];
            Array.Fill(pixels, (byte)255);
            Draw(code, pixels, width, width / 3, (height / 3) + offset, 2);

            Assert.True(QrFrameDecoder.TryDecode(pixels, width, height, width, out var text), $"Not read {offset} rows down");
            Assert.Equal(Link, text);
        }
    }

    [Theory]
    [InlineData(BarcodeFormat.DATA_MATRIX)]
    [InlineData(BarcodeFormat.CODE_128)]
    public void A_barcode_that_is_no_qr_code_is_not_read(BarcodeFormat format)
    {
        BitMatrix code = format == BarcodeFormat.DATA_MATRIX
            ? new DataMatrixWriter().encode(Link, format, 0, 0)
            : new Code128Writer().encode(Link, format, 0, 0);
        const int scale = 4;
        var width = (code.Width * scale) + 80;
        var height = (code.Height * scale) + 80;
        var pixels = new byte[width * height];
        Array.Fill(pixels, (byte)255);
        Draw(code, pixels, width, 40, 40, scale);

        Assert.False(QrFrameDecoder.TryDecode(pixels, width, height, width, out var text));
        Assert.Null(text);
    }

    [Fact]
    public void A_width_or_height_of_zero_is_refused()
    {
        var pixels = new byte[100];

        Assert.Throws<ArgumentOutOfRangeException>(() => QrFrameDecoder.TryDecode(pixels, 0, 10, 10, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => QrFrameDecoder.TryDecode(pixels, 10, 0, 10, out _));
    }

    [Fact]
    public void A_plane_of_exactly_the_cap_is_read_and_one_byte_more_is_refused()
    {
        // One row whose stride is the whole cap: the span needs only the row's one pixel.
        var pixels = new byte[] { 255 };

        Assert.False(QrFrameDecoder.TryDecode(pixels, 1, 1, QrFrameDecoder.MaxPlaneBytes, out _));
        Assert.Throws<ArgumentException>(() => QrFrameDecoder.TryDecode(pixels, 1, 1, QrFrameDecoder.MaxPlaneBytes + 1, out _));
    }

    [Fact]
    public void No_frame_byte_stays_in_the_shared_buffer_after_a_read()
    {
        var frame = Frame(Link, 300);
        Assert.True(QrFrameDecoder.TryDecode(frame.Pixels, frame.Width, frame.Height, frame.Width, out _));

        // The pool hands this thread back the buffer the read just returned.
        var buffer = ArrayPool<byte>.Shared.Rent(frame.Pixels.Length);
        try
        {
            Assert.All(buffer.AsSpan(0, frame.Pixels.Length).ToArray(), b => Assert.Equal(0, b));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    [Fact]
    public void A_second_read_reuses_the_buffer_instead_of_allocating_the_frame_again()
    {
        // A wide row stride makes the plane ten times the picture, so the copy dwarfs what ZXing allocates.
        var frame = Frame(Link, 300);
        var stride = frame.Width * 10;
        var padded = new byte[stride * frame.Height];
        for (var y = 0; y < frame.Height; y++)
        {
            Array.Copy(frame.Pixels, y * frame.Width, padded, y * stride, frame.Width);
        }

        Assert.True(QrFrameDecoder.TryDecode(padded, frame.Width, frame.Height, stride, out _));
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.True(QrFrameDecoder.TryDecode(padded, frame.Width, frame.Height, stride, out _));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(allocated < padded.Length, $"The second read allocated {allocated} bytes for a {padded.Length}-byte plane");
    }

    private static void Draw(BitMatrix code, byte[] pixels, int stride, int left, int top, int scale)
    {
        for (var y = 0; y < code.Height * scale; y++)
        {
            for (var x = 0; x < code.Width * scale; x++)
            {
                if (code[x / scale, y / scale])
                {
                    pixels[((top + y) * stride) + left + x] = 0;
                }
            }
        }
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
