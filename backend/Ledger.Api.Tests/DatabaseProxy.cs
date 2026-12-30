using System.Net;
using System.Net.Sockets;

namespace Ledger.Api.Tests;

public enum ProxyMode
{
    Forward,
    /// <summary>Cut every connection, like a stopped database.</summary>
    Down,
    /// <summary>Accept data but never answer, like a hung database.</summary>
    Frozen,
    /// <summary>Cut the connection instead of passing on the next COMMIT.</summary>
    CutBeforeCommit,
    /// <summary>Pass on the next COMMIT, wait until PostgreSQL has confirmed it, then cut the connection.</summary>
    CutAfterCommit,
}

/// <summary>Sits between the API and PostgreSQL to create failures at an exact moment.</summary>
public sealed class DatabaseProxy : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly string _host;
    private readonly int _port;
    private readonly List<TcpClient> _open = [];
    private volatile ProxyMode _mode;

    public DatabaseProxy(string host, int port)
    {
        (_host, _port) = (host, port);
        _listener.Start();
        _ = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public ProxyMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            if (value == ProxyMode.Down)
                CloseAll();
        }
    }

    public void Dispose()
    {
        _listener.Stop();
        CloseAll();
    }

    private void CloseAll()
    {
        lock (_open)
        {
            _open.ForEach(c => c.Dispose());
            _open.Clear();
        }
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
                _ = ServeAsync(await _listener.AcceptTcpClientAsync());
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
            // Stopped.
        }
    }

    private async Task ServeAsync(TcpClient api)
    {
        using var client = api;
        using var server = new TcpClient();
        if (_mode == ProxyMode.Down)
            return;
        lock (_open)
            _open.AddRange([client, server]);
        try
        {
            await server.ConnectAsync(_host, _port);
            await Task.WhenAny(
                PumpAsync(client.GetStream(), server.GetStream(), toServer: true),
                PumpAsync(server.GetStream(), client.GetStream(), toServer: false));
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // The connection was cut, which is the point.
        }
    }

    private async Task PumpAsync(NetworkStream from, NetworkStream to, bool toServer)
    {
        var buffer = new byte[64 * 1024];
        var dropAnswers = false;
        int read;
        while ((read = await from.ReadAsync(buffer)) > 0)
        {
            var data = buffer.AsMemory(0, read);
            var isCommit = data.Span.IndexOf("COMMIT"u8) >= 0;

            if (_mode == ProxyMode.Frozen)
                dropAnswers = true;
            if (dropAnswers)
                continue;
            if (toServer && isCommit && _mode == ProxyMode.CutBeforeCommit)
                break;
            // PostgreSQL answers a completed commit with the tag "COMMIT".
            if (!toServer && isCommit && _mode == ProxyMode.CutAfterCommit)
                break;
            await to.WriteAsync(data);
        }
        if (_mode is ProxyMode.CutBeforeCommit or ProxyMode.CutAfterCommit)
            _mode = ProxyMode.Forward;
    }
}
