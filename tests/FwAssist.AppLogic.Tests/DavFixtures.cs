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

    /// <summary>The path a request asks for; a request without an address fails the test.</summary>
    public static string RequestPath(HttpRequestMessage request) => Assert.IsType<Uri>(request.RequestUri).AbsolutePath;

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

/// <summary>
/// A body that hands out <paramref name="head"/> and then waits for ever, the way a stalled server
/// keeps a connection open without sending more. <see cref="Stalled"/> completes once a read waits.
/// </summary>
internal sealed class StallingStream(byte[] head) : Stream
{
    private readonly TaskCompletionSource _stalled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _headSent;

    public Task Stalled => _stalled.Task;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_headSent && head.Length > 0)
        {
            _headSent = true;
            head.CopyTo(buffer);
            return head.Length;
        }

        var never = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using (cancellationToken.Register(() => never.TrySetCanceled(cancellationToken)))
        {
            _stalled.TrySetResult();
            await never.Task;
        }

        return 0;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>
/// A body that hands out one byte per read and lets <paramref name="perByte"/> pass on the clock
/// before each: slow, but never silent for long. A read whose token is already cancelled fails.
/// </summary>
internal sealed class TricklingStream(byte[] body, FwAssist.Testing.FakeTimeProvider time, TimeSpan perByte) : Stream
{
    private int _sent;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_sent == body.Length)
        {
            return ValueTask.FromResult(0);
        }

        time.Advance(perByte);
        cancellationToken.ThrowIfCancellationRequested();
        buffer.Span[0] = body[_sent++];
        return ValueTask.FromResult(1);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
