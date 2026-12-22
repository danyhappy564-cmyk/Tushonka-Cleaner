#nullable enable
using System;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace Tushonka.Cleaner.Client.Performance;

/// <summary>
/// Plain HTTP to the SPT server's settings route. The <c>requestcompressed: 0</c> / <c>responsecompressed: 0</c>
/// headers make <c>SptHttpListener</c> exchange plain JSON instead of zlib. The request body still has to be
/// shuffled the way the server expects (only the reply is exempt). Blocking — call it from a thread-pool
/// thread, never the main thread.
/// </summary>
internal static class ServerLink
{
    private static string? _backend;

    // SPT serves a self-signed certificate; this client only ever talks to the SPT server.
    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
        UseProxy = false,
    }) { Timeout = TimeSpan.FromSeconds(5) };

    public static string? BackendUrl => _backend ??= FindBackend();

    private static string? FindBackend()
    {
        // SPT's own answer first: it has already parsed the launch argument.
        var host = SPTushonka.Common.Http.RequestHandler.Host;
        if (!string.IsNullOrEmpty(host))
        {
            return host.TrimEnd('/');
        }

        // The launcher's -config={...} JSON can arrive with its quotes stripped by Windows argument parsing
        // ({BackendUrl:https://127.0.0.1:6969,...}), so read it leniently.
        foreach (var arg in Environment.GetCommandLineArgs())
        {
            var match = Regex.Match(arg, "BackendUrl[\"']?\\s*:\\s*[\"']?([^\"',}\\s]+)");
            if (match.Success)
            {
                return match.Groups[1].Value.TrimEnd('/');
            }
        }

        return null;
    }

    public static string Send(string method, string path, string? json)
    {
        var backend = BackendUrl ?? throw new InvalidOperationException("no -config BackendUrl launch argument");
        using var request = new HttpRequestMessage(new HttpMethod(method), backend + path);
        request.Headers.Add("requestcompressed", "0");
        request.Headers.Add("responsecompressed", "0");
        if (json is not null)
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            request.Content = new ByteArrayContent(SPTushonka.Common.Http.Shuffle.RequestNeedsPacking(path)
                ? SPTushonka.Common.Http.Shuffle.Pack(body) : body);
        }

        using var response = Http.Send(request);
        response.EnsureSuccessStatusCode();
        using var reader = new System.IO.StreamReader(response.Content.ReadAsStream(), Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
