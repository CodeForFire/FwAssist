using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.AppLogic.Tests;

public sealed class DocumentTypesTests
{
    [Theory]
    [InlineData("Plan.pdf", "application/pdf")]
    [InlineData("PLAN.PDF", "application/pdf")]
    [InlineData("Atemschutz/Plan.pdf", "application/pdf")]
    [InlineData("Foto.jpg", "image/jpeg")]
    [InlineData("Foto.jpeg", "image/jpeg")]
    [InlineData("Lageplan.png", "image/png")]
    [InlineData("Karte.gif", "image/gif")]
    [InlineData("Karte.webp", "image/webp")]
    [InlineData("Scan.bmp", "image/bmp")]
    [InlineData("IMG_0001.HEIC", "image/heic")]
    [InlineData("IMG_0001.heif", "image/heif")]
    [InlineData("Einweisung.mp4", "video/mp4")]
    [InlineData("Einweisung.m4v", "video/mp4")]
    [InlineData("Einweisung.3gp", "video/3gpp")]
    [InlineData("Einweisung.webm", "video/webm")]
    [InlineData("Einweisung.mkv", "video/x-matroska")]
    [InlineData("Einweisung.MOV", "video/quicktime")]
    public void Pdf_image_and_video_files_are_allowed_with_their_mime_type(string name, string mime)
    {
        Assert.True(DocumentTypes.TryGetMimeType(name, out var actual));
        Assert.Equal(mime, actual);
        Assert.True(DocumentTypes.IsAllowed(name));
    }

    [Theory]
    [InlineData("Logo.svg")]
    [InlineData("Logo.SVGZ")]
    [InlineData("Dienstplan.docx")]
    [InlineData("Makro.docm")]
    [InlineData("Liste.xlsx")]
    [InlineData("Seite.html")]
    [InlineData("Seite.htm")]
    [InlineData("Notiz.txt")]
    [InlineData("App.apk")]
    [InlineData("Archiv.zip")]
    [InlineData("Skript.js")]
    [InlineData("Bericht.pdf.apk")]
    [InlineData("Bericht.pdf ")]
    [InlineData("Bericht.")]
    [InlineData("Bericht")]
    [InlineData("")]
    public void Every_other_type_is_refused(string name)
    {
        Assert.False(DocumentTypes.TryGetMimeType(name, out var mime));
        Assert.Null(mime);
        Assert.False(DocumentTypes.IsAllowed(name));
    }
}
