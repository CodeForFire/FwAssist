using System.Net;
using System.Text;

namespace FwAssist.AppLogic.Tests;

/// <summary>WebDAV answers and a scripted HTTP handler, shared by the share library's and the shelf's tests.</summary>
internal static class DavFixtures
{
    public static string Folder(string href) =>
        $"<d:response><d:href>{href}</d:href><d:propstat><d:prop><d:resourcetype><d:collection/></d:resourcetype></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>";

    public static string DavFile(string href) =>
        $"<d:response><d:href>{href}</d:href><d:propstat><d:prop><d:getcontentlength>5</d:getcontentlength><d:getetag>\"e\"</d:getetag><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>";

    public static HttpResponseMessage Multistatus(params string[] responses) =>
        new((HttpStatusCode)207) { Content = new StringContent($"<?xml version=\"1.0\"?><d:multistatus xmlns:d=\"DAV:\">{string.Concat(responses)}</d:multistatus>", Encoding.UTF8, "application/xml") };

    public static string FileOfSize(string href, long size, string etag) =>
        $"<d:response><d:href>{href}</d:href><d:propstat><d:prop><d:getcontentlength>{size}</d:getcontentlength>{(etag.Length == 0 ? string.Empty : $"<d:getetag>\"{etag}\"</d:getetag>")}<d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>";

    public static string NamedFolder(string href, string displayName) =>
        $"<d:response><d:href>{href}</d:href><d:propstat><d:prop><d:displayname>{displayName}</d:displayname><d:resourcetype><d:collection/></d:resourcetype></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>";
}

internal sealed class FakeHandler : HttpMessageHandler
{
    private Func<HttpRequestMessage, HttpResponseMessage> _respond = _ => new HttpResponseMessage(HttpStatusCode.InternalServerError);

    public int Requests { get; private set; }

    public Func<HttpRequestMessage, HttpResponseMessage> Current => _respond;

    public void Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests++;
        return Task.FromResult(_respond(request));
    }
}
