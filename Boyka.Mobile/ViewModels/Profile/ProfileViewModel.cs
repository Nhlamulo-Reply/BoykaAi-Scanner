using System.Collections.ObjectModel;
using System.Net;
using System.Text.Json;
using Boyka.Mobile.Models.Notifications;
using Boyka.Mobile.Services.Accounts;
using Boyka.Mobile.Services.Api;
using Boyka.Mobile.Services.Notifications;
using Boyka.Mobile.ViewModels.Base;

namespace Boyka.Mobile.ViewModels.Profile;

public sealed class ProfileViewModel : ObservableObject
{
    private readonly IBoykaApiClient _apiClient;
    private readonly IBackendEndpointProvider _endpointProvider;
    private readonly ISelectedAccountStore _selectedAccountStore;
    private readonly IInAppNotificationService _notificationService;
    private bool _isBusy;
    private bool _isCheckingNotifications;
    private string _baseUrl;
    private string _connectionStatus;
    private Color _connectionStatusColor;
    private string _connectionMessage;
    private string _errorMessage = string.Empty;
    private string _notificationStatusMessage = "Notifications have not been checked yet.";
    private string _notificationErrorMessage = string.Empty;
    private string _preferredSymbols;
    private string _preferredTimeframes;
    private bool _notifyNewSignals;
    private bool _notifyTradeUpdates;

    private const string PreferredSymbolsKey = "preferred_symbols";
    private const string PreferredTimeframesKey = "preferred_timeframes";
    private const string NotifyNewSignalsKey = "notify_new_signals";
    private const string NotifyTradeUpdatesKey = "notify_trade_updates";

    public ObservableCollection<InAppNotification> Notifications { get; } = [];

    public string BaseUrl
    {
        get => _baseUrl;
        set => SetProperty(ref _baseUrl, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanTestConnection));
                OnPropertyChanged(nameof(CanCheckNotifications));
            }
        }
    }

    public bool CanTestConnection => !IsBusy && !IsCheckingNotifications;
    public bool CanCheckNotifications => !IsBusy && !IsCheckingNotifications && _endpointProvider.IsConfigured;

    public bool IsCheckingNotifications
    {
        get => _isCheckingNotifications;
        private set
        {
            if (SetProperty(ref _isCheckingNotifications, value))
            {
                OnPropertyChanged(nameof(CanTestConnection));
                OnPropertyChanged(nameof(CanCheckNotifications));
                OnPropertyChanged(nameof(CheckNotificationsButtonText));
            }
        }
    }

    public string CheckNotificationsButtonText =>
        IsCheckingNotifications ? "Checking…" : "Check for updates";

    public string PreferredSymbols
    {
        get => _preferredSymbols;
        set
        {
            if (SetProperty(ref _preferredSymbols, value))
                Preferences.Default.Set(PreferredSymbolsKey, value);
        }
    }

    public string PreferredTimeframes
    {
        get => _preferredTimeframes;
        set
        {
            if (SetProperty(ref _preferredTimeframes, value))
                Preferences.Default.Set(PreferredTimeframesKey, value);
        }
    }

    public bool NotifyNewSignals
    {
        get => _notifyNewSignals;
        set
        {
            if (SetProperty(ref _notifyNewSignals, value))
                Preferences.Default.Set(NotifyNewSignalsKey, value);
        }
    }

    public bool NotifyTradeUpdates
    {
        get => _notifyTradeUpdates;
        set
        {
            if (SetProperty(ref _notifyTradeUpdates, value))
                Preferences.Default.Set(NotifyTradeUpdatesKey, value);
        }
    }

    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    public Color ConnectionStatusColor
    {
        get => _connectionStatusColor;
        private set => SetProperty(ref _connectionStatusColor, value);
    }

    public string ConnectionMessage
    {
        get => _connectionMessage;
        private set => SetProperty(ref _connectionMessage, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasNotifications => Notifications.Count > 0;
    public bool HasNoNotifications => Notifications.Count == 0;
    public bool HasUnreadNotifications => Notifications.Any(notification => !notification.IsRead);
    public int UnreadNotificationCount => Notifications.Count(notification => !notification.IsRead);
    public string UnreadNotificationText => UnreadNotificationCount == 1
        ? "1 unread"
        : $"{UnreadNotificationCount} unread";
    public string NotificationStatusMessage
    {
        get => _notificationStatusMessage;
        private set => SetProperty(ref _notificationStatusMessage, value);
    }

    public string NotificationErrorMessage
    {
        get => _notificationErrorMessage;
        private set
        {
            if (SetProperty(ref _notificationErrorMessage, value))
                OnPropertyChanged(nameof(HasNotificationError));
        }
    }

    public bool HasNotificationError => !string.IsNullOrWhiteSpace(NotificationErrorMessage);
    public string AppVersionText => $"Boyka AI · version {AppInfo.Current.VersionString}";
    public string SelectedAccountStatusText => _selectedAccountStore.SelectedAccountId is null
        ? "NOT SET"
        : "SELECTED";
    public string SelectedAccountDescription => _selectedAccountStore.SelectedAccountId is null
        ? "Select an account from Home. This preference is stored on this device."
        : "A trading account is selected on Home. Account access is not protected by a mobile sign-in session.";
    public Color SelectedAccountStatusColor => _selectedAccountStore.SelectedAccountId is null
        ? Color.FromArgb("#F5B95F")
        : Color.FromArgb("#35C98A");
    public string ThemeStatusText => "Dark theme · currently the only supported app theme";

    public ProfileViewModel(
        IBoykaApiClient apiClient,
        IBackendEndpointProvider endpointProvider,
        ISelectedAccountStore selectedAccountStore,
        IInAppNotificationService notificationService)
    {
        _apiClient = apiClient;
        _endpointProvider = endpointProvider;
        _selectedAccountStore = selectedAccountStore;
        _notificationService = notificationService;
        _baseUrl = endpointProvider.BaseUrl;
        _preferredSymbols = Preferences.Default.Get(PreferredSymbolsKey, string.Empty);
        _preferredTimeframes = Preferences.Default.Get(PreferredTimeframesKey, string.Empty);
        _notifyNewSignals = Preferences.Default.Get(NotifyNewSignalsKey, true);
        _notifyTradeUpdates = Preferences.Default.Get(NotifyTradeUpdatesKey, true);
        _connectionStatus = endpointProvider.IsConfigured
            ? "API · Not checked"
            : "API · Not configured";
        _connectionStatusColor = endpointProvider.IsConfigured
            ? Color.FromArgb("#55D6E8")
            : Color.FromArgb("#F5B95F");
        _connectionMessage = endpointProvider.IsConfigured
            ? "Save and test the URL to confirm the API is reachable."
            : "Enter a Boyka API base URL to connect.";
    }

    public async Task LoadNotificationsAsync()
    {
        try
        {
            ReplaceNotifications(await _notificationService.LoadAsync());
        }
        catch (InvalidDataException ex)
        {
            NotificationErrorMessage = ex.Message;
        }
    }

    public async Task LoadAsync()
    {
        OnPropertyChanged(nameof(SelectedAccountStatusText));
        OnPropertyChanged(nameof(SelectedAccountDescription));
        OnPropertyChanged(nameof(SelectedAccountStatusColor));
        await LoadNotificationsAsync();
    }

    public async Task CheckForNotificationUpdatesAsync(CancellationToken cancellationToken = default)
    {
        if (IsCheckingNotifications)
            return;

        if (!_endpointProvider.IsConfigured)
        {
            NotificationErrorMessage = "Set a valid API base URL before checking for notifications.";
            return;
        }

        IsCheckingNotifications = true;
        NotificationErrorMessage = string.Empty;
        try
        {
            var preferredSymbols = PreferredSymbols
                .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(symbol => symbol.ToUpperInvariant())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var result = await _notificationService.CheckForUpdatesAsync(
                _selectedAccountStore.SelectedAccountId,
                _endpointProvider.BaseUrl,
                NotifyNewSignals,
                NotifyTradeUpdates,
                preferredSymbols,
                cancellationToken);

            ReplaceNotifications(result.Notifications);
            NotificationStatusMessage = result.CreatedBaseline
                ? "Baseline saved. New API changes will appear here after future checks."
                : result.AddedCount == 0
                    ? $"Checked {DateTime.Now:t}. No new updates."
                    : $"Checked {DateTime.Now:t}. {result.AddedCount} new update(s).";
        }
        catch (BackendApiException ex)
        {
            NotificationErrorMessage = ex.Message;
        }
        catch (HttpRequestException)
        {
            NotificationErrorMessage = "Could not reach the API. Saved in-app notifications are still available.";
        }
        catch (TaskCanceledException)
        {
            NotificationErrorMessage = "Checking notifications timed out. Try again when the API is reachable.";
        }
        catch (JsonException)
        {
            NotificationErrorMessage = "The API notification data could not be read.";
        }
        catch (InvalidDataException ex)
        {
            NotificationErrorMessage = ex.Message;
        }
        finally
        {
            IsCheckingNotifications = false;
        }
    }

    public void MarkAllNotificationsRead()
    {
        try
        {
            _notificationService.MarkAllRead();
            foreach (var notification in Notifications)
                notification.IsRead = true;
            NotifyNotificationCountsChanged();
        }
        catch (InvalidDataException ex)
        {
            NotificationErrorMessage = ex.Message;
        }
    }

    public InAppNotificationDestination? MarkNotificationRead(Guid notificationId)
    {
        var notification = Notifications.FirstOrDefault(item => item.Id == notificationId);
        if (notification is null)
            return null;

        try
        {
            _notificationService.MarkRead(notificationId);
            notification.IsRead = true;
            NotifyNotificationCountsChanged();
            return notification.Destination;
        }
        catch (InvalidDataException ex)
        {
            NotificationErrorMessage = ex.Message;
            return null;
        }
    }

    public async Task SaveAndTestAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            _endpointProvider.SetBaseUrl(BaseUrl);
            BaseUrl = _endpointProvider.BaseUrl;
            ConnectionStatus = "API · Checking";
            ConnectionStatusColor = Color.FromArgb("#55D6E8");
            ConnectionMessage = "Contacting the account endpoint…";

            var accounts = await _apiClient.GetAccountsAsync(cancellationToken);
            ConnectionStatus = "API · Reachable";
            ConnectionStatusColor = Color.FromArgb("#35C98A");
            ConnectionMessage = accounts.Count == 0
                ? "The API responded successfully; no trading accounts are available."
                : $"The API responded successfully and returned {accounts.Count} account(s).";
        }
        catch (ArgumentException ex)
        {
            SetFailure("API · Invalid URL", ex.Message);
        }
        catch (BackendApiException ex)
        {
            var status = ex.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "API · Authentication required",
                HttpStatusCode.Forbidden => "API · Access denied",
                HttpStatusCode.NotFound => "API · Endpoint not found",
                _ => $"API · Error {(int)ex.StatusCode}"
            };
            SetFailure(status, ex.Message);
        }
        catch (HttpRequestException)
        {
            SetFailure(
                "API · Unavailable",
                "Could not reach the API. Check the URL, that the backend is running, and that this device can reach the host.");
        }
        catch (TaskCanceledException)
        {
            SetFailure("API · Timed out", "The API request timed out. Check the connection and try again.");
        }
        catch (JsonException)
        {
            SetFailure("API · Invalid response", "The response could not be read as a Boyka API response.");
        }
        catch (InvalidDataException ex)
        {
            SetFailure("API · Invalid response", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetFailure(string status, string message)
    {
        ConnectionStatus = status;
        ConnectionStatusColor = Color.FromArgb("#FF626E");
        ConnectionMessage = "The connection test failed.";
        ErrorMessage = message;
    }

    private void ReplaceNotifications(IEnumerable<InAppNotification> notifications)
    {
        Notifications.Clear();
        foreach (var notification in notifications)
            Notifications.Add(notification);

        NotifyNotificationCountsChanged();
    }

    private void NotifyNotificationCountsChanged()
    {
        OnPropertyChanged(nameof(HasNotifications));
        OnPropertyChanged(nameof(HasNoNotifications));
        OnPropertyChanged(nameof(HasUnreadNotifications));
        OnPropertyChanged(nameof(UnreadNotificationCount));
        OnPropertyChanged(nameof(UnreadNotificationText));
    }
}
