using System.Text.Json;
using SocketIOClient;

namespace LaundrifyDesktop.Services;

/// <summary>Menerima event realtime dari server. Handler dijalankan di UI thread lewat SynchronizationContext.</summary>
public sealed class SocketService : IDisposable
{
    private static readonly string[] Events =
    {
        "order:created", "order:updated", "order:deleted",
        "customer:created", "customer:updated",
        "service:created", "service:updated", "service:deleted",
    };

    private readonly SocketIOClient.SocketIO _socket;
    private readonly SynchronizationContext _ui;

    /// <summary>(nama event, id entitas, pesan siap tampil dari server)</summary>
    public event Action<string, string?, string?>? ServerEvent;

    public SocketService(string baseUrl, string token)
    {
        _ui = SynchronizationContext.Current ?? new SynchronizationContext();
        _socket = new SocketIOClient.SocketIO(baseUrl, new SocketIOOptions
        {
            Auth = new Dictionary<string, string> { ["token"] = token },
            Reconnection = true,
        });

        foreach (var ev in Events)
        {
            var name = ev;
            _socket.On(name, response =>
            {
                string? id = null, message = null;
                try
                {
                    var el = response.GetValue<JsonElement>();
                    if (el.TryGetProperty("id", out var i)) id = i.ToString();
                    if (el.TryGetProperty("message", out var m)) message = m.GetString();
                }
                catch { /* payload tak terbaca */ }
                _ui.Post(_ => ServerEvent?.Invoke(name, id, message), null);
            });
        }
    }

    public Task ConnectAsync() => _socket.ConnectAsync();

    public void Dispose() => _socket.Dispose();
}
