using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Forkcast.Infrastructure.Mealie.Tests;

internal sealed class LoopbackServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly string _response;
    private readonly Task _serving;

    public LoopbackServer(string response)
    {
        _response = response;
        _listener.Start();
        Url = new Uri($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");
        _serving = ServeAsync();
    }

    public Uri Url { get; }

    public List<string> Requests { get; } = [];

    public static string Response(string status, string body, params string[] headers) =>
        string.Join("\r\n", [
            $"HTTP/1.1 {status}",
            $"Content-Length: {Encoding.UTF8.GetByteCount(body)}",
            "Connection: close",
            .. headers,
            "",
            body,
        ]);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _serving;
        _listener.Dispose();
        _stop.Dispose();
    }

    private static bool IsComplete(string request) =>
        request.StartsWith('\u0016') || request.Contains("\r\n\r\n");

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                using var connection = await _listener.AcceptTcpClientAsync(_stop.Token);
                await AnswerAsync(connection.GetStream());
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
        }
    }

    private async Task AnswerAsync(NetworkStream stream)
    {
        var request = new StringBuilder();
        var buffer = new byte[4096];
        while (!IsComplete(request.ToString()))
        {
            var read = await stream.ReadAsync(buffer, _stop.Token);
            if (read == 0)
            {
                return;
            }

            request.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }

        Requests.Add(request.ToString());

        try
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes(_response), _stop.Token);
        }
        catch (IOException)
        {
        }
    }
}
