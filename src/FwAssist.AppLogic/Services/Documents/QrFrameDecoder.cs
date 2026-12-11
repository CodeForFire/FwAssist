using System.Buffers;
using System.Diagnostics.CodeAnalysis;

using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>Reads a QR code out of one camera frame's luminance plane.</summary>
public static class QrFrameDecoder
{
    /// <summary>
    /// The largest Y plane read, stride included: 32 MiB, four times a 4K frame. Anything larger is no
    /// camera frame, and is refused before a buffer is rented for it.
    /// </summary>
    public const int MaxPlaneBytes = 32 * 1024 * 1024;

    // QRCodeReader reads QR codes only, so no POSSIBLE_FORMATS hint: it would be ignored. TRY_HARDER
    // looks at every row for the finder patterns, which a small code in a large frame needs.
    private static readonly Dictionary<DecodeHintType, object> Hints = new()
    {
        // Stryker disable once Boolean : runs only in the static initializer, before a mutant is switched on; A_small_code_in_a_camera_sized_frame_is_read_wherever_it_sits fails without it.
        [DecodeHintType.TRY_HARDER] = true,
    };

    /// <summary>
    /// Looks for one QR code in the frame's Y plane, <paramref name="rowStride"/> bytes from one row to
    /// the next. False when there is none, or when its text is longer than
    /// <see cref="NextcloudShareLink.MaxLinkLength"/>. The text is hostile: the caller parses it.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The span is too short for the width, height and stride, or the plane is larger than <see cref="MaxPlaneBytes"/>.
    /// </exception>
    [SuppressMessage("Design", "CA1031", Justification = "A frame that ZXing chokes on is a frame without a code: the documented false return, and the next frame is tried.")]
    public static bool TryDecode(ReadOnlySpan<byte> luminance, int width, int height, int rowStride, [NotNullWhen(true)] out string? text)
    {
        text = null;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (rowStride < width)
        {
            throw new ArgumentException("The row stride is narrower than the width.", nameof(rowStride));
        }

        var needed = ((long)rowStride * (height - 1)) + width;
        if (luminance.Length < needed)
        {
            throw new ArgumentException("The buffer is too small for its width, height and row stride.", nameof(luminance));
        }

        // ZXing takes a full-stride array; the last row of a camera plane may stop short of the stride.
        // It never checks the array's length, so a rented one, longer than needed, is fine.
        var planeSize = (long)rowStride * height;
        if (planeSize > MaxPlaneBytes)
        {
            throw new ArgumentException("The frame is too large.", nameof(height));
        }

        var plane = ArrayPool<byte>.Shared.Rent((int)planeSize);
        try
        {
            luminance[..(int)needed].CopyTo(plane);

            // Stryker disable once Boolean : a mirrored frame reads the same, because ZXing's QR decoder also tries the mirror image.
            var source = new PlanarYUVLuminanceSource(plane, rowStride, height, 0, 0, width, height, false);
            var bitmap = new BinaryBitmap(new HybridBinarizer(source));
            var result = new QRCodeReader().decode(bitmap, Hints);
            if (result?.Text is { Length: > 0 and <= NextcloudShareLink.MaxLinkLength } found)
            {
                text = found;
                return true;
            }

            return false;
        }
        catch (Exception)
        {
            // ZXing.Net 0.16 reports a frame it cannot read as null, not by throwing, so no test reaches
            // this; it guards the camera thread should a later version throw.
            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(plane, clearArray: true);
        }
    }
}
