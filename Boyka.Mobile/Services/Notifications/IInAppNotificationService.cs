using Boyka.Mobile.Models.Notifications;

namespace Boyka.Mobile.Services.Notifications;

public interface IInAppNotificationService
{
    Task<IReadOnlyList<InAppNotification>> LoadAsync();

    Task<NotificationSyncResult> CheckForUpdatesAsync(
        Guid? accountId,
        string endpoint,
        bool notifyNewSignals,
        bool notifyTradeUpdates,
        IReadOnlySet<string> preferredSymbols,
        CancellationToken cancellationToken = default);

    void MarkRead(Guid notificationId);
    void MarkAllRead();
}

public sealed record NotificationSyncResult(
    IReadOnlyList<InAppNotification> Notifications,
    int AddedCount,
    bool CreatedBaseline);
