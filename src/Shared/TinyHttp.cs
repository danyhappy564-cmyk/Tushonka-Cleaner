using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Tushonka.Cleaner;

/// <summary>
/// 관리 페이지용 작은 HTTP 서버. .NET의 HttpListener는 윈도 http.sys를 써서 "같은 네트워크 허용"에 관리자 권한이
/// 필요하므로 소켓으로 직접 받는다. 요청 하나에 연결 하나(Connection: close), 본문은 Content-Length만 받는다.
/// 처리 함수는 작업 스레드에서 불린다.
/// </summary>
public sealed class TinyHttp : IDisposable
{
    public const int MaxBody = 64 * 1024;
    private const int MaxHead = 16 * 1024;
    private const int TimeoutMs = 5000;

    public sealed class Request
    {
        internal readonly Dictionary<string, string> Headers = new(StringComparer.OrdinalIgnoreCase);
        public string Method { get; internal set; } = "";
        public string Path { get; internal set; } = "";
        public string Body { get; internal set; } = "";
        public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;
    }

    public sealed class Response
    {
        public int Status = 200;
        public string? Location;
        public string ContentType = "text/html; charset=utf-8";
        public string Body = string.Empty;

        public static Response Json(string json, int status = 200) => new() { Status = status, ContentType = "application/json; charset=utf-8", Body = json };
        public static Response Text(string text, int status) => new() { Status = status, ContentType = "text/plain; charset=utf-8", Body = text };
    }

    private readonly TcpListener _listener;
    private readonly Func<Request, Response> _handler;
    private volatile bool _stopped;

    /// <summary>바로 받기 시작한다. 포트를 다른 프로그램이 쓰는 중이면 SocketException. 포트 0 = 빈 포트.</summary>
    public TinyHttp(IPAddress address, int port, Func<Request, Response> handler)
    {
        _handler = handler;
        _listener = new TcpListener(address, port) { ExclusiveAddressUse = true };
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        new Thread(Accept) { IsBackground = true, Name = "Tushonka Cleaner web" }.Start();
    }

    public int Port { get; }

    public void Dispose()
    {
        _stopped = true;
        _listener.Stop();
    }

    private void Accept()
    {
        while (!_stopped)
        {
            TcpClient client;
            try { client = _listener.AcceptTcpClient(); }
            catch (Exception) when (_stopped) { return; }
            catch (SocketException) { Thread.Sleep(50); continue; }
            catch (Exception) { return; }
            // 말없이 붙어만 있는 연결이 다른 요청을 막지 않게 연결마다 따로 처리한다.
            new Thread(() => Serve(client)) { IsBackground = true, Name = "Tushonka Cleaner web request" }.Start();
        }
    }

    private void Serve(TcpClient client)
    {
        using (client)
        {
            try
            {
                client.ReceiveTimeout = client.SendTimeout = TimeoutMs;
                client.NoDelay = true;
                var stream = client.GetStream();
                Response reply;
                bool drain = false;
                try
                {
                    var request = Read(stream, out var refusal);
                    drain = refusal != null;
                    reply = refusal ?? _handler(request);
                }
                catch (IOException) { return; }
                catch (Exception ex) { reply = Response.Text(ex.Message, 500); }
                Write(stream, reply);
                if (drain) Drain(client, stream);
            }
            catch (Exception)
            {
                // 브라우저가 먼저 끊음
            }
        }
    }

    private static Request Read(Stream stream, out Response? refusal)
    {
        var request = new Request();
        refusal = null;
        var buffer = new byte[MaxHead];
        int filled = 0, end;
        while ((end = buffer.AsSpan(0, filled).IndexOf("\r\n\r\n"u8)) < 0)
        {
            if (filled == buffer.Length) { refusal = Response.Text("Header too large", 431); return request; }
            int read = stream.Read(buffer, filled, buffer.Length - filled);
            if (read == 0) throw new IOException("closed");
            filled += read;
        }

        var lines = Encoding.Latin1.GetString(buffer, 0, end).Split("\r\n");
        var first = lines[0].Split(' ');
        if (first.Length != 3 || !first[1].StartsWith('/') || !first[2].StartsWith("HTTP/1.", StringComparison.Ordinal))
        {
            refusal = Response.Text("Bad request", 400);
            return request;
        }

        request.Method = first[0];
        int query = first[1].IndexOf('?');
        request.Path = Uri.UnescapeDataString(query < 0 ? first[1] : first[1][..query]);
        for (int i = 1; i < lines.Length; i++)
        {
            int colon = lines[i].IndexOf(':');
            if (colon > 0) request.Headers[lines[i][..colon].Trim()] = lines[i][(colon + 1)..].Trim();
        }

        if (request.Header("Transfer-Encoding") != null) { refusal = Response.Text("Length required", 411); return request; }
        int length = 0;
        if (request.Header("Content-Length") is { } text &&
            (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out length) || length > MaxBody))
        {
            refusal = Response.Text("Request too large", 413);
            return request;
        }

        var body = new byte[length];
        int have = Math.Min(length, filled - end - 4);
        Array.Copy(buffer, end + 4, body, 0, have);
        if (request.Header("Expect") != null && have < length) stream.Write("HTTP/1.1 100 Continue\r\n\r\n"u8);
        stream.ReadExactly(body, have, length - have);
        request.Body = Encoding.UTF8.GetString(body);
        return request;
    }

    private static void Write(Stream stream, Response reply)
    {
        var body = Encoding.UTF8.GetBytes(reply.Body);
        var head = new StringBuilder()
            .Append("HTTP/1.1 ").Append(reply.Status).Append(' ').Append((HttpStatusCode)reply.Status).Append("\r\n")
            .Append("Content-Type: ").Append(reply.ContentType).Append("\r\n")
            .Append("Content-Length: ").Append(body.Length).Append("\r\n")
            .Append("Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n");
        if (reply.Location != null) head.Append("Location: ").Append(reply.Location).Append("\r\n");
        stream.Write(Encoding.ASCII.GetBytes(head.Append("\r\n").ToString()));
        stream.Write(body);
        stream.Flush();
    }

    /// <summary>거절한 요청의 남은 본문을 조금 읽어 버린다. 안 읽고 닫으면 윈도가 연결을 끊어 답이 안 보인다.</summary>
    private static void Drain(TcpClient client, Stream stream)
    {
        client.Client.Shutdown(SocketShutdown.Send);
        client.ReceiveTimeout = 500;
        var buffer = new byte[8192];
        for (int total = 0; total < 1024 * 1024;)
        {
            int read = stream.Read(buffer, 0, buffer.Length);
            if (read == 0) return;
            total += read;
        }
    }
}
