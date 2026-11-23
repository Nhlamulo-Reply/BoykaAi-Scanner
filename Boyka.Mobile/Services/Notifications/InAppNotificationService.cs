using System.Text.Json;
using Boyka.Mobile.Models.Notifications;
using Boyka.Mobile.Models.Signals;
using Boyka.Mobile.Models.Trades;
using Boyka.Mobile.Services.Api;

namespace Boyka.Mobile.Services.Notifications;

public sealed class InAppNotificationService : IInAppNotificationService
{
    private const string StatePreferenceKey = "in_app_notification_state";
    private const int MaximumNotifications = 100;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IBoykaApiClient _apiClient;
    private NotificationState? _state;

    public InAppNotificationService(IBoykaApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<IReadOnlyList<InAppNotification>> LoadAsync()
    {
        EnsureLoaded();
        return Task.FromResult<IReadOnlyList<InAppNotification>>(
            _state!.Notifications.OrderByDescending(item => item.CreatedAt).ToArray());
    }

    public async Task<NotificationSyncResult> CheckForUpdatesAsync(
        Guid? accountId,
        string endpoint,
        bool notifyNewSignals,
        bool notifyTradeUpdates,
        IReadOnlySet<string> preferredSymbols,
        CancellationToken cancellationToken = default)
    {
        EnsureLoaded();
        var state = _state!;
        var endpointChanged = !string.Equals(state.Endpoint, endpoint, StringComparison.OrdinalIgnoreCase);
        var signalBaselineExists = state.HasSignalBaseline && !endpointChanged;
        var tradeBaselineExists =
            state.HasTradeBaseline
            && !endpointChanged
            && state.AccountId == accountId;

        var signals = await _apiClient.GetSignalsAsync(cancellationToken);
        var orders = accountId is Guid selectedAccountId
            ? (await _apiClient.GetTradeOrdersAsync(cancellationToken))
                .Where(order => order.TradingAccountId == selectedAccountId)
                .ToArray()
            : [];

        var signalStatuses = ToSignalStatusMap(signals);
        var tradeStatuses = ToTradeStatusMap(orders);
        var newNotifications = new List<InAppNotification>();

        if (signalBaselineExists)
        {
            foreach (var signal in signals.OrderBy(signal => signal.CreatedAt))
            {
                var isNew = !state.SignalStatuses.ContainsKey(signal.Id);
                var statusChanged =
                    !isNew
                    && state.SignalStatuses.TryGetValue(signal.Id, out var previousStatus)
                    && previousStatus != (int)signal.Status;

                if ((!isNew && !statusChanged)
                    || !notifyNewSignals
                    || !IsPreferredSymbol(signal.Symbol, preferredSymbols))
                {
                    continue;
                }

                newNotifications.Add(
                    new InAppNotification
                    {
                        Id = Guid.NewGuid(),
                        Title = isNew ? "New signal · review needed" : "Signal status updated",
                        Message = $"{signal.Symbol} {signal.DirectionLabel} · {signal.StatusLabel}",
                        CreatedAt = DateTime.UtcNow,
                        Destination = InAppNotificationDestination.Signals
                    });
            }
        }

        if (tradeBaselineExists && notifyTradeUpdates)
        {
            foreach (var order in orders.OrderBy(order => order.CreatedAt))
            {
                var isNew = !state.TradeStatuses.ContainsKey(order.Id);
                var statusChanged =
                    !isNew
                    && state.TradeStatuses.TryGetValue(order.Id, out var previousStatus)
                    && previousStatus != (int)order.Status;

                if (!isNew && !statusChanged)
                    continue;

                var notification = await CreateTradeNotificationAsync(order, cancellationToken);
                if (notification is null)
                    continue;

                newNotifications.Add(notification);
            }
        }

        foreach (var notification in newNotifications)
            AddNotification(state, notification);

        state.Endpoint = endpoint;
        state.AccountId = accountId;
        state.SignalStatuses = signalStatuses;
        state.HasSignalBaseline = true;
        if (accountId is not null)
        {
            state.TradeStatuses = tradeStatuses;
            state.HasTradeBaseline = true;
        }

        SaveState();
        return new NotificationSyncResult(
            state.Notifications.OrderByDescending(item => item.CreatedAt).ToArray(),
            newNotifications.Count,
            !signalBaselineExists || (accountId is not null && !tradeBaselineExists));
    }

    public void MarkRead(Guid notificationId)
    {
        EnsureLoaded();
        var notification = _state!.Notifications.FirstOrDefault(item => item.Id == notificationId);
        if (notification is null || notification.IsRead)
            return;

        notification.IsRead = true;
        SaveState();
    }

    public void MarkAllRead()
    {
        EnsureLoaded();
        foreach (var notification in _state!.Notifications)
            notification.IsRead = true;

        SaveState();
    }

    private async Task<InAppNotification?> CreateTradeNotificationAsync(
        TradeOrderDto order,
        CancellationToken cancellationToken)
    {
        var title = order.Status switch
        {
            TradeOrderStatus.Queued => "Trade queued for MT5",
            TradeOrderStatus.SentToMT5 => "Trade delivered to MT5",
            TradeOrderStatus.Executed => "Execution result updated",
            TradeOrderStatus.Rejected => "Trade rejected",
            TradeOrderStatus.Cancelled => "Trade cancelled",
            _ => null
        };

        if (title is null)
            return null;

        var message = $"{order.DirectionLabel} {order.Symbol} · {order.VolumeText} lot(s)";
        if (order.Status is TradeOrderStatus.Executed or TradeOrderStatus.Rejected)
        {
            var executions = await _apiClient.GetTradeExecutionsAsync(order.Id, cancellationToken);
            var execution = executions.OrderByDescending(item => item.ExecutedAt).FirstOrDefault();
            message += execution?.ExecutionStatus switch
            {
                TradeExecutionStatus.Success => " · broker fill confirmed",
                TradeExecutionStatus.PartiallyFilled => " · partially filled",
                TradeExecutionStatus.Rejected => " · rejected by broker",
                TradeExecutionStatus.Failed => " · broker execution failed",
                TradeExecutionStatus.Unknown => " · broker result unknown",
                _ => order.Status == TradeOrderStatus.Executed
                    ? " · backend says executed; fill is unconfirmed"
                    : string.Empty
            };
        }
        else if (order.Status == TradeOrderStatus.Queued)
        {
            message += " · not yet delivered or filled";
        }
        else if (order.Status == TradeOrderStatus.SentToMT5)
        {
            message += " · waiting for broker acknowledgement";
        }

        return new InAppNotification
        {
            Id = Guid.NewGuid(),
            Title = title,
            Message = message,
            CreatedAt = DateTime.UtcNow,
            Destination = InAppNotificationDestination.Trades
        };
    }

    private void EnsureLoaded()
    {
        if (_state is not null)
            return;

        var json = Preferences.Default.Get(StatePreferenceKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json))
        {
            _state = new NotificationState();
            return;
        }

        try
        {
            _state = JsonSerializer.Deserialize<NotificationState>(json, JsonOptions)
                ?? throw new InvalidDataException("Saved notification data was empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Saved notification data could not be read.", ex);
        }
    }

    private void SaveState() =>
        Preferences.Default.Set(StatePreferenceKey, JsonSerializer.Serialize(_state, JsonOptions));

    private static Dictionary<Guid, int> ToSignalStatusMap(IReadOnlyList<TradeSignalDto> signals) =>
        signals.ToDictionary(signal => signal.Id, signal => (int)signal.Status);

    private static Dictionary<Guid, int> ToTradeStatusMap(IReadOnlyList<TradeOrderDto> orders) =>
        orders.ToDictionary(order => order.Id, order => (int)order.Status);

    private static bool IsPreferredSymbol(string symbol, IReadOnlySet<string> preferredSymbols) =>
        preferredSymbols.Count == 0 || preferredSymbols.Contains(symbol);

    private static void AddNotification(NotificationState state, InAppNotification notification)
    {
        state.Notifications.Add(notification);
        if (state.Notifications.Count > MaximumNotifications)
        {
            state.Notifications = state.Notifications
                .OrderByDescending(item => item.CreatedAt)
                .Take(MaximumNotifications)
                .ToList();
        }
    }

    private sealed class NotificationState
    {
        public string Endpoint { get; set; } = string.Empty;
        public Guid? AccountId { get; set; }
        public bool HasSignalBaseline { get; set; }
        public bool HasTradeBaseline { get; set; }
        public Dictionary<Guid, int> SignalStatuses { get; set; } = [];
        public Dictionary<Guid, int> TradeStatuses { get; set; } = [];
        public List<InAppNotification> Notifications { get; set; } = [];
    }
}
