using System.Net;
using System.Net.Sockets;
using System.Text;
using Tushonka.Cleaner;
using Xunit;

namespace Tushonka.Cleaner.Tests;

public sealed class TinyHttpTests : IDisposable
{
    private readonly TinyHttp _server;
    private readonly HttpClient _client;

    public TinyHttpTests()
    {
        _server = new TinyHttp(IPAddress.Loopback, 0, Handle);
        _client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{_server.Port}/"), Timeout = TimeSpan.FromSeconds(5) };
    }

    private static TinyHttp.Response Handle(TinyHttp.Request r) => r.Path switch
    {
        "/boom" => throw new InvalidOperationException("boom"),
        "/gone" => new TinyHttp.Response { Status = 302, Location = "./" },
        _ => new TinyHttp.Response { ContentType = "text/plain; charset=utf-8", Body = $"{r.Method} {r.Path} {r.Header("X-RamCleaner")} [{r.Body}]" },
    };

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
    }

    [Fact]
    public async Task Get_drops_the_query_and_answers_utf8()
    {
        var reply = await _client.GetAsync("api/live?x=1");
        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        Assert.Equal("GET /api/live  []", await reply.Content.ReadAsStringAsync());
        Assert.Equal("no-store", reply.Headers.CacheControl!.ToString());
        Assert.Equal("nosniff", reply.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Post_carries_headers_and_a_korean_body()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/settings") { Content = new StringContent("값=가나다", Encoding.UTF8, "application/x-www-form-urlencoded") };
        request.Headers.Add("x-ramcleaner", "1");
        var reply = await _client.SendAsync(request);
        Assert.Equal("POST /api/settings 1 [값=가나다]", await reply.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Redirect_and_handler_error()
    {
        using var plain = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = _client.BaseAddress };
        var gone = await plain.GetAsync("gone");
        Assert.Equal(HttpStatusCode.Found, gone.StatusCode);
        Assert.Equal("./", gone.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.InternalServerError, (await _client.GetAsync("boom")).StatusCode);
    }

    [Fact]
    public async Task Too_large_body_is_refused()
    {
        var reply = await _client.PostAsync("api/settings", new StringContent(new string('a', TinyHttp.MaxBody + 1)));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, reply.StatusCode);
    }

    [Fact]
    public async Task Garbage_and_silent_connections_do_not_block_others()
    {
        using var silent = new TcpClient();
        await silent.ConnectAsync(IPAddress.Loopback, _server.Port);
        using var garbage = new TcpClient();
        await garbage.ConnectAsync(IPAddress.Loopback, _server.Port);
        await garbage.GetStream().WriteAsync("\0\0nonsense\r\n\r\n"u8.ToArray());
        using var reader = new StreamReader(garbage.GetStream());
        Assert.StartsWith("HTTP/1.1 400", await reader.ReadLineAsync());
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("ok")).StatusCode);
    }

    [Fact]
    public void Port_in_use_is_reported()
    {
        Assert.Throws<SocketException>(() => new TinyHttp(IPAddress.Loopback, _server.Port, Handle));
    }

    [Fact]
    public async Task Stops_answering_after_dispose()
    {
        _server.Dispose();
        await Assert.ThrowsAsync<HttpRequestException>(() => _client.GetAsync("ok"));
    }
}
