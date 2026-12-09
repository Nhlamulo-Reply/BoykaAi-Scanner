using Microsoft.AspNetCore.SignalR.Client;

namespace Boyka.Mobile.Services.Api;

public sealed class SignalUpdatesClient : ISignalUpdatesClient, IAsyncDisposable
{
    private readonly IBackendEndpointProvider _endpointProvider;
    private HubConnection? _connection;
    public event Func<Task>? SignalCreated;

    public SignalUpdatesClient(IBackendEndpointProvider endpointProvider) => _endpointProvider = endpointProvider;

    public async Task EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        if (_connection?.State == HubConnectionState.Connected) return;
        var hubUri = new Uri(_endpointProvider.GetBaseUri(), "hubs/signals");
        _connection ??= new HubConnectionBuilder().WithUrl(hubUri).WithAutomaticReconnect().Build();
        _connection.On<object>("signalCreated", async _ =>
        {
            if (SignalCreated is { } handler) await handler.Invoke();
        });
        await _connection.StartAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
    }
}
