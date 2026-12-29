using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Notchwick.Core.Drawer;

namespace Notchwick.Tests;

/// <summary>Over real connections, on this computer only.</summary>
public sealed class ShareServerTests : IAsyncLifetime
{
    private readonly string _folder = Directory.CreateTempSubdirectory("share").FullName;
    private readonly HttpClient _http = new();
    private readonly byte[] _photo = new byte[3_000_000];
    private ShareServer _server = null!;

    public Task InitializeAsync()
    {
        new Random(1).NextBytes(_photo);
        File.WriteAllBytes(Path.Combine(_folder, "Tatil \"yaz\" ğüş.jpg".Replace("\"", "'")), _photo);
        File.WriteAllText(Path.Combine(_folder, "not.txt"), "merhaba");
        var list = new DrawerList();
        list.Add(Directory.GetFiles(_folder).Order());
        _server = new ShareServer(IPAddress.Loopback, list.Items, () => DrawerTextTests.Look("black", "#4CC2FF"));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _server.DisposeAsync();
        Directory.Delete(_folder, true);
    }

    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(25);
        Assert.True(condition());
    }

    [Fact]
    public async Task Page_lists_the_files_and_allows_only_its_own_script()
    {
        var answer = await _http.GetAsync(_server.Url);
        var page = await answer.Content.ReadAsStringAsync();
        Assert.Contains("Tatil &#39;yaz&#39; ", page);
        Assert.Contains("href=\"all.zip\"", page);
        var policy = Assert.Single(answer.Headers.GetValues("Content-Security-Policy"));
        Assert.StartsWith("default-src 'none'", policy);
        Assert.False(_server.Progress.HasStarted); // looking is not downloading
    }

    [Fact]
    public async Task File_arrives_whole_under_its_real_name_and_counts_as_delivered()
    {
        var answer = await _http.GetAsync(_server.Url + "f/1");
        Assert.Equal("Tatil 'yaz' ğüş.jpg", answer.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.Equal(_photo, await answer.Content.ReadAsByteArrayAsync());
        await Until(() => _server.Progress.Active == 0);
        Assert.Equal([0.0, 1.0], _server.Progress.Read().Files);
        Assert.False(_server.Progress.AllDelivered);
    }

    [Fact]
    public async Task Archive_holds_every_file_and_finishes_the_transfer()
    {
        using var zip = new ZipArchive(new MemoryStream(await _http.GetByteArrayAsync(_server.Url + "all.zip")));
        Assert.Equal(2, zip.Entries.Count);
        using var photo = new MemoryStream();
        zip.Entries[1].Open().CopyTo(photo);
        Assert.Equal(_photo, photo.ToArray());
        await Until(() => _server.Progress.AllDelivered);
        Assert.Equal("""{"files":[100,100],"done":true}""", await _http.GetStringAsync(_server.Url + "s"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("yanlis/")]
    [InlineData("yanlis/f/0")]
    [InlineData("favicon.ico")]
    public async Task Without_the_token_there_is_nothing(string path)
    {
        var root = new Uri(_server.Url).GetLeftPart(UriPartial.Authority) + "/";
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync(root + path)).StatusCode);
    }

    [Theory]
    [InlineData("f/2")]
    [InlineData("f/-1")]
    [InlineData("f/..%2f..%2fwindows")]
    [InlineData("f/not.txt")]
    public async Task Only_the_given_files_can_be_named(string path) =>
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync(_server.Url + path)).StatusCode);

    [Fact]
    public async Task Nothing_can_be_sent_to_the_computer() =>
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _http.PostAsync(_server.Url, new StringContent("x"))).StatusCode);

    [Fact]
    public async Task A_connection_that_breaks_off_is_not_a_delivery()
    {
        var url = new Uri(_server.Url);
        using (var client = new TcpClient { ReceiveBufferSize = 8192 })
        {
            await client.ConnectAsync(url.Host, url.Port);
            var stream = client.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"GET {url.AbsolutePath}f/1 HTTP/1.1\r\n\r\n"));
            await stream.ReadExactlyAsync(new byte[20_000]);
            Assert.Equal(1, _server.Progress.Active);
            client.LingerState = new LingerOption(true, 0);
        }
        await Until(() => _server.Progress.Active == 0);
        Assert.Equal(0, _server.Progress.Read().Total);
    }

    [Fact]
    public async Task Nothing_answers_after_closing()
    {
        await _server.DisposeAsync();
        await Assert.ThrowsAsync<HttpRequestException>(() => _http.GetAsync(_server.Url));
    }
}
