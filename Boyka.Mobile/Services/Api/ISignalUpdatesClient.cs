namespace Boyka.Mobile.Services.Api;

public interface ISignalUpdatesClient
{
    event Func<Task>? SignalCreated;
    Task EnsureStartedAsync(CancellationToken cancellationToken = default);
}
