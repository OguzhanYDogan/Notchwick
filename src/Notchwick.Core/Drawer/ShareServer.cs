using System.Buffers;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Notchwick.Core.Drawer;

/// <summary>
/// A very small web server that offers the drawer's files to a phone on the same network. It answers only under a
/// random path, only reads, and only knows the files it was given: a request names one by number, never by path.
/// </summary>
public sealed class ShareServer : IAsyncDisposable
{
    private const int MaxConnections = 24, MaxHeader = 16 * 1024, BufferSize = 64 * 1024;
    private static readonly TimeSpan HeaderTime = TimeSpan.FromSeconds(10), StallTime = TimeSpan.FromSeconds(60), CloseTime = TimeSpan.FromSeconds(15);

    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _slots = new(MaxConnections);
    private readonly IReadOnlyList<DrawerItem> _items;
    private readonly Func<PageLook> _look;
    private readonly byte[] _token;
    private readonly int[] _all;
    private readonly Task _accepting;

    public TransferProgress Progress { get; }

    /// <summary>The phone has opened the page.</summary>
    public bool WasOpened { get; private set; }

    /// <summary>What the QR code holds.</summary>
    public string Url { get; }

    /// <summary>A file could not be read, or a connection failed in an unexpected way. Raised on a server thread.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Listens on this one address, not on every network the computer is in.</summary>
    /// <param name="look">Asked each time the page is opened, on a server thread.</param>
    public ShareServer(IPAddress address, IReadOnlyList<DrawerItem> items, Func<PageLook> look)
    {
        _look = look;
        _items = items.ToArray();
        _all = Enumerable.Range(0, _items.Count).ToArray();
        Progress = new TransferProgress(_items.Select(i => i.Size));
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(12)).Replace('+', '-').Replace('/', '_');
        _token = Encoding.ASCII.GetBytes(token);
        _listener = new TcpListener(address, 0);
        _listener.Start();
        Url = $"http://{address}:{((IPEndPoint)_listener.LocalEndpoint).Port}/{token}/";
        _accepting = AcceptAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_stop.IsCancellationRequested) return;
        await _stop.CancelAsync();
        _listener.Stop();
        await _accepting;
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await _slots.WaitAsync(_stop.Token).ConfigureAwait(false);
                var socket = await _listener.AcceptSocketAsync(_stop.Token).ConfigureAwait(false);
                _ = Task.Run(() => ServeAsync(socket));
            }
            catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException) { return; }
            catch (SocketException e)
            {
                _slots.Release();
                if (_stop.IsCancellationRequested) return;
                Failed?.Invoke(e);
                await Task.Delay(200).ConfigureAwait(false);
            }
        }
    }

    private async Task ServeAsync(Socket socket)
    {
        try
        {
            socket.NoDelay = true;
            // What sits in the buffer counts as sent, so it is kept small.
            socket.SendBufferSize = 256 * 1024;
            await using var stream = new NetworkStream(socket, ownsSocket: true);
            if (await ReadRequestAsync(stream).ConfigureAwait(false) is not var (method, path)) return;
            await AnswerAsync(socket, stream, method, path).ConfigureAwait(false);
        }
        catch (Exception e) when (IsHangUp(e)) { /* the phone went away or the drawer closed */ }
        catch (Exception e) { Failed?.Invoke(e); }
        finally
        {
            socket.Dispose();
            _slots.Release();
        }
    }

    private static bool IsHangUp(Exception e) =>
        e is OperationCanceledException or ObjectDisposedException or SocketException || e is IOException { InnerException: SocketException };

    /// <summary>The first line of the request; null when it is not one. The headers are read but not needed.</summary>
    private async Task<(string Method, string Path)?> ReadRequestAsync(NetworkStream stream)
    {
        using var time = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        time.CancelAfter(HeaderTime);
        var buffer = new byte[MaxHeader];
        var length = 0;
        while (buffer.AsSpan(0, length).IndexOf("\r\n\r\n"u8) < 0)
        {
            if (length == buffer.Length) return null;
            var read = await stream.ReadAsync(buffer.AsMemory(length), time.Token).ConfigureAwait(false);
            if (read == 0) return null;
            length += read;
        }
        var line = Encoding.ASCII.GetString(buffer, 0, buffer.AsSpan(0, length).IndexOf("\r\n"u8)).Split(' ');
        return line is [var method, var path, "HTTP/1.1" or "HTTP/1.0"] ? (method, path) : null;
    }

    private async Task AnswerAsync(Socket socket, NetworkStream stream, string method, string path)
    {
        var parts = path.Split('?')[0].Split('/');
        // Compared in constant time, so the answer's delay tells nothing about the token.
        if (parts.Length < 3 || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[1]), _token))
        {
            await SendTextAsync(stream, method, "404 Not Found", "text/plain", "").ConfigureAwait(false);
            return;
        }
        if (method is not ("GET" or "HEAD"))
        {
            await SendTextAsync(stream, method, "405 Method Not Allowed", "text/plain", "").ConfigureAwait(false);
            return;
        }
        switch (parts[2..])
        {
            case [""]:
                WasOpened = true;
                var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
                await SendTextAsync(stream, method, "200 OK", "text/html", PhonePage.Render(_items, _look(), nonce),
                    $"Content-Security-Policy: default-src 'none'; font-src data:; style-src 'nonce-{nonce}'; script-src 'nonce-{nonce}'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'\r\n").ConfigureAwait(false);
                break;
            case ["s"]:
                var files = string.Join(',', Progress.Read().Files.Select(f => (int)(f * 100)));
                await SendTextAsync(stream, method, "200 OK", "application/json",
                    $$"""{"files":[{{files}}],"done":{{(Progress.AllDelivered ? "true" : "false")}}}""").ConfigureAwait(false);
                break;
            case ["f", var number] when int.TryParse(number, out var i) && i >= 0 && i < _items.Count:
                await SendFileAsync(socket, stream, method, i).ConfigureAwait(false);
                break;
            case ["all.zip"]:
                await SendArchiveAsync(socket, stream, method).ConfigureAwait(false);
                break;
            default:
                await SendTextAsync(stream, method, "404 Not Found", "text/plain", "").ConfigureAwait(false);
                break;
        }
    }

    private Task SendHeadAsync(Stream stream, string status, string type, string more) => WriteAsync(stream, Encoding.ASCII.GetBytes(
        $"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n{more}\r\n"));

    private async Task SendTextAsync(Stream stream, string method, string status, string type, string text, string more = "")
    {
        var body = Encoding.UTF8.GetBytes(text);
        await SendHeadAsync(stream, status, type + "; charset=utf-8", $"Content-Length: {body.Length}\r\n{more}").ConfigureAwait(false);
        if (method == "GET") await WriteAsync(stream, body).ConfigureAwait(false);
    }

    private async Task SendFileAsync(Socket socket, NetworkStream stream, string method, int index)
    {
        FileStream file;
        try { file = Open(_items[index]); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Failed?.Invoke(e);
            await SendTextAsync(stream, method, "404 Not Found", "text/plain", "Dosya artık yerinde değil.").ConfigureAwait(false);
            return;
        }
        await using (file)
        {
            var length = file.Length;
            await SendHeadAsync(stream, "200 OK", "application/octet-stream", $"Content-Length: {length}\r\n{Attachment(_items[index].Name)}").ConfigureAwait(false);
            if (method == "HEAD") return;
            await TrackAsync([index], async () =>
            {
                await CopyAsync(file, stream, index, length).ConfigureAwait(false);
                await ConfirmAsync(socket, stream).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
    }

    private async Task SendArchiveAsync(Socket socket, NetworkStream stream, string method)
    {
        // Its size is not known beforehand. Sent in chunks, a connection that breaks off is not taken for the end.
        await SendHeadAsync(stream, "200 OK", "application/zip", "Transfer-Encoding: chunked\r\n" + Attachment("Notchwick.zip")).ConfigureAwait(false);
        if (method == "HEAD") return;
        await TrackAsync(_all, async () =>
        {
            await using (var chunks = new ChunkStream(this, stream))
            {
                await using (var buffered = new BufferedStream(chunks, BufferSize))
                await using (var zip = await ZipArchive.CreateAsync(buffered, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8).ConfigureAwait(false))
                {
                    var names = UniqueNames.For(_items.Select(i => i.Name));
                    for (var i = 0; i < _items.Count; i++)
                    {
                        await using var file = Open(_items[i]);
                        // Photos and videos are compressed already: speed matters more.
                        var entry = zip.CreateEntry(names[i], CompressionLevel.Fastest);
                        await using var target = await entry.OpenAsync(_stop.Token).ConfigureAwait(false);
                        await CopyAsync(file, target, i, file.Length).ConfigureAwait(false);
                    }
                }
            }
            await WriteAsync(stream, "0\r\n\r\n"u8.ToArray()).ConfigureAwait(false);
            await ConfirmAsync(socket, stream).ConfigureAwait(false);
        }).ConfigureAwait(false);
    }

    private async Task TrackAsync(int[] files, Func<Task> send)
    {
        var delivered = false;
        Progress.Begin(files);
        try
        {
            await send().ConfigureAwait(false);
            delivered = true;
        }
        finally { Progress.End(files, delivered); }
    }

    private static FileStream Open(DrawerItem item) => new(item.Path, FileMode.Open, FileAccess.Read,
        FileShare.ReadWrite | FileShare.Delete, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

    /// <summary>Copies exactly the announced number of bytes; a file cut short meanwhile breaks the download off.</summary>
    private async Task CopyAsync(FileStream file, Stream to, int index, long length)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        try
        {
            for (long sent = 0; sent < length;)
            {
                var read = await file.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, length - sent)), _stop.Token).ConfigureAwait(false);
                if (read == 0) throw new EndOfStreamException(_items[index].Name);
                await WriteAsync(to, buffer.AsMemory(0, read)).ConfigureAwait(false);
                Progress.Report(index, sent += read);
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }

    private async Task WriteAsync(Stream stream, ReadOnlyMemory<byte> data)
    {
        using var time = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        time.CancelAfter(StallTime); // the phone fell asleep or left the network
        await stream.WriteAsync(data, time.Token).ConfigureAwait(false);
    }

    /// <summary>
    /// Written is not yet received: waits until the phone closes its end, which it does once it has everything.
    /// Some keep the connection open; then everything has at least left this computer's hands without an error.
    /// </summary>
    private async Task ConfirmAsync(Socket socket, NetworkStream stream)
    {
        socket.Shutdown(SocketShutdown.Send);
        using var time = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        time.CancelAfter(CloseTime);
        var rest = new byte[256];
        try { while (await stream.ReadAsync(rest, time.Token).ConfigureAwait(false) > 0) { } }
        catch (OperationCanceledException) when (!_stop.IsCancellationRequested) { }
    }

    /// <summary>Saved, not shown. The second form carries the real name; the first is for software that cannot read it.</summary>
    private static string Attachment(string name)
    {
        var plain = new string(name.Select(c => c is >= ' ' and < '\x7f' and not ('"' or '\\' or '%') ? c : '_').ToArray());
        return $"Content-Disposition: attachment; filename=\"{plain}\"; filename*=UTF-8''{Uri.EscapeDataString(name)}\r\n";
    }

    /// <summary>Wraps what is written in HTTP chunks. The closing chunk is written only after a complete archive.</summary>
    private sealed class ChunkStream(ShareServer server, Stream inner) : Stream
    {
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancel = default)
        {
            if (data.Length == 0) return; // an empty chunk would mean the end
            await server.WriteAsync(inner, Encoding.ASCII.GetBytes($"{data.Length:X}\r\n")).ConfigureAwait(false);
            await server.WriteAsync(inner, data).ConfigureAwait(false);
            await server.WriteAsync(inner, "\r\n"u8.ToArray()).ConfigureAwait(false);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancel) => WriteAsync(buffer.AsMemory(offset, count), cancel).AsTask();
        public override void Write(byte[] buffer, int offset, int count) => WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
        public override void Flush() { }
        public override Task FlushAsync(CancellationToken cancel) => Task.CompletedTask;
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
