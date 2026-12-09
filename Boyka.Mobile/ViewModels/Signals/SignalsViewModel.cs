using System.Collections.ObjectModel;
using System.Net;
using System.Text.Json;
using Boyka.Mobile.Models.Signals;
using Boyka.Mobile.Services.Api;
using Boyka.Mobile.Services.Trades;
using Boyka.Mobile.ViewModels.Base;

namespace Boyka.Mobile.ViewModels.Signals;

public sealed class SignalsViewModel : ObservableObject
{
    private readonly IBoykaApiClient _apiClient;
    private readonly IBackendEndpointProvider _endpointProvider;
    private readonly ITradeReviewContext _tradeReviewContext;
    private readonly ISignalUpdatesClient _signalUpdates;
    private bool _isLoading;
    private bool _hasLoadedOnce;
    private bool _isStale;
    private string _errorMessage = string.Empty;
    private string _apiStatusText = "API · Not checked";
    private Color _apiStatusColor = Color.FromArgb("#55D6E8");
    private string _lastUpdatedText = "Not checked yet";
    private string _symbolSearch = string.Empty;
    private string _selectedDirectionFilter = "All";
    private string _selectedStatusFilter = "All";
    private string _selectedDateFilter = "Any time";
    private TradeSignalDto? _selectedSignal;

    public ObservableCollection<TradeSignalDto> Signals { get; } = [];
    public ObservableCollection<TradeSignalDto> FilteredSignals { get; } = [];
    public string[] DirectionFilters { get; } = ["All", "BUY", "SELL"];
    public string[] StatusFilters { get; } = ["All", "Pending", "Active", "Closed", "Cancelled"];
    public string[] DateFilters { get; } = ["Any time", "Today", "Last 7 days", "Last 30 days"];

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnPropertyChanged(nameof(CanRefresh));
                OnPropertyChanged(nameof(RefreshButtonText));
                OnPropertyChanged(nameof(EmptyStateTitle));
                OnPropertyChanged(nameof(EmptyStateMessage));
            }
        }
    }

    public bool CanRefresh => !IsLoading;
    public string RefreshButtonText => IsLoading ? "Refreshing…" : "Refresh";

    public bool HasLoadedOnce
    {
        get => _hasLoadedOnce;
        private set
        {
            if (SetProperty(ref _hasLoadedOnce, value))
            {
                OnPropertyChanged(nameof(IsEmpty));
                OnPropertyChanged(nameof(HasNoFilterResults));
                OnPropertyChanged(nameof(EmptyStateTitle));
                OnPropertyChanged(nameof(EmptyStateMessage));
            }
        }
    }

    public bool IsStale
    {
        get => _isStale;
        private set
        {
            if (SetProperty(ref _isStale, value))
                OnPropertyChanged(nameof(StaleMessage));
        }
    }

    public string StaleMessage => IsStale
        ? $"Showing previously loaded signals. Last successful refresh: {LastUpdatedText}."
        : string.Empty;

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
                OnPropertyChanged(nameof(IsEmpty));
                OnPropertyChanged(nameof(EmptyStateTitle));
                OnPropertyChanged(nameof(EmptyStateMessage));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsEmpty => HasLoadedOnce && FilteredSignals.Count == 0 && !HasError;
    public bool HasNoFilterResults => HasLoadedOnce && Signals.Count > 0 && FilteredSignals.Count == 0;
    public bool ShowEmptyState => IsFeedVisible && FilteredSignals.Count == 0;
    public string EmptyStateTitle => !_endpointProvider.IsConfigured
        ? "Connect the API"
        : IsLoading
            ? "Loading signals…"
            : HasError
                ? "Signals unavailable"
                : HasNoFilterResults
                    ? "No matching signals"
                    : HasLoadedOnce
                        ? "No signals yet"
                        : "Signal feed";

    public string EmptyStateMessage => !_endpointProvider.IsConfigured
        ? "Set the API base URL in Profile to load live signal data."
        : IsLoading
            ? "Fetching the latest signal feed."
            : HasError
                ? ErrorMessage
                : HasNoFilterResults
                    ? "Try changing the filters or symbol search."
                    : HasLoadedOnce
                        ? "The API returned no signals."
                        : "Refresh to load signals from the Boyka API.";

    public string ApiStatusText
    {
        get => _apiStatusText;
        private set => SetProperty(ref _apiStatusText, value);
    }

    public Color ApiStatusColor
    {
        get => _apiStatusColor;
        private set => SetProperty(ref _apiStatusColor, value);
    }

    public string LastUpdatedText
    {
        get => _lastUpdatedText;
        private set
        {
            if (SetProperty(ref _lastUpdatedText, value))
                OnPropertyChanged(nameof(StaleMessage));
        }
    }

    public string SymbolSearch
    {
        get => _symbolSearch;
        set
        {
            if (SetProperty(ref _symbolSearch, value))
                ApplyFilters();
        }
    }

    public string SelectedDirectionFilter
    {
        get => _selectedDirectionFilter;
        set
        {
            if (SetProperty(ref _selectedDirectionFilter, value))
                ApplyFilters();
        }
    }

    public string SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            if (SetProperty(ref _selectedStatusFilter, value))
                ApplyFilters();
        }
    }

    public string SelectedDateFilter
    {
        get => _selectedDateFilter;
        set
        {
            if (SetProperty(ref _selectedDateFilter, value))
                ApplyFilters();
        }
    }

    public TradeSignalDto? SelectedSignal
    {
        get => _selectedSignal;
        private set
        {
            if (SetProperty(ref _selectedSignal, value))
            {
                OnPropertyChanged(nameof(IsDetailVisible));
                OnPropertyChanged(nameof(IsFeedVisible));
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(SelectedSignalAgeText));
                OnPropertyChanged(nameof(SelectedSignalCreatedText));
                OnPropertyChanged(nameof(SelectedSignalDirectionColor));
                OnPropertyChanged(nameof(SelectedSignalStatusColor));
            }
        }
    }

    public bool IsDetailVisible => SelectedSignal is not null;
    public bool IsFeedVisible => SelectedSignal is null;

    public string SelectedSignalAgeText => SelectedSignal is null
        ? string.Empty
        : FormatAge(SelectedSignal.CreatedAt);

    public string SelectedSignalCreatedText => SelectedSignal?.CreatedAt.ToLocalTime().ToString("g") ?? string.Empty;

    public Color SelectedSignalDirectionColor => SelectedSignal?.Direction switch
    {
        SignalDirection.Buy => Color.FromArgb("#35C98A"),
        SignalDirection.Sell => Color.FromArgb("#F07878"),
        _ => Color.FromArgb("#9AA9BA")
    };

    public Color SelectedSignalStatusColor => SelectedSignal?.Status switch
    {
        SignalStatus.Active => Color.FromArgb("#35C98A"),
        SignalStatus.Pending => Color.FromArgb("#F5B95F"),
        SignalStatus.Closed => Color.FromArgb("#9AA9BA"),
        SignalStatus.Cancelled => Color.FromArgb("#FF626E"),
        _ => Color.FromArgb("#9AA9BA")
    };

    public SignalsViewModel(
        IBoykaApiClient apiClient,
        IBackendEndpointProvider endpointProvider,
        ITradeReviewContext tradeReviewContext,
        ISignalUpdatesClient signalUpdates)
    {
        _apiClient = apiClient;
        _endpointProvider = endpointProvider;
        _tradeReviewContext = tradeReviewContext;
        _signalUpdates = signalUpdates;
        _signalUpdates.SignalCreated += OnSignalCreatedAsync;
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try { await _signalUpdates.EnsureStartedAsync(cancellationToken); }
        catch { /* HTTP polling remains the reliable fallback. */ }
        if (IsLoading)
            return;

        ErrorMessage = string.Empty;
        if (!_endpointProvider.IsConfigured)
        {
            ApiStatusText = "API · Not configured";
            ApiStatusColor = Color.FromArgb("#F5B95F");
            ErrorMessage = "Set the API base URL in Profile before loading signals.";
            IsStale = Signals.Count > 0;
            return;
        }

        IsLoading = true;
        ApiStatusText = "API · Checking";
        ApiStatusColor = Color.FromArgb("#55D6E8");
        var selectedId = SelectedSignal?.Id;

        try
        {
            var signals = await _apiClient.GetSignalsAsync(cancellationToken);
            Signals.Clear();
            foreach (var signal in signals.OrderByDescending(signal => signal.CreatedAt))
                Signals.Add(signal);

            HasLoadedOnce = true;
            IsStale = false;
            ApiStatusText = "API · Reachable";
            ApiStatusColor = Color.FromArgb("#35C98A");
            LastUpdatedText = $"Updated {DateTime.Now:t}";

            SelectedSignal = selectedId is Guid id
                ? Signals.FirstOrDefault(signal => signal.Id == id)
                : null;
            ApplyFilters();
        }
        catch (BackendApiException ex)
        {
            SetApiFailure(ex);
        }
        catch (HttpRequestException)
        {
            SetNetworkFailure("Could not reach the API. Check the URL, that the backend is running, and that this device can reach the host.");
        }
        catch (TaskCanceledException)
        {
            SetNetworkFailure("The API request timed out. Check the connection and try again.");
        }
        catch (JsonException)
        {
            SetApiFailure("The signal response could not be read. Check that the configured URL points to the Boyka API.");
        }
        catch (InvalidDataException ex)
        {
            SetApiFailure(ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task SelectSignalAsync(
        TradeSignalDto signal,
        CancellationToken cancellationToken = default)
    {
        SelectedSignal = signal;
        ErrorMessage = string.Empty;

        try
        {
            SelectedSignal = await _apiClient.GetSignalAsync(signal.Id, cancellationToken);
        }
        catch (BackendApiException ex)
        {
            SetDetailFailure(ex.Message);
        }
        catch (HttpRequestException)
        {
            SetDetailFailure("Could not refresh this signal's details. Showing the list data.");
        }
        catch (TaskCanceledException)
        {
            SetDetailFailure("Refreshing this signal timed out. Showing the list data.");
        }
        catch (JsonException)
        {
            SetDetailFailure("The signal detail response could not be read. Showing the list data.");
        }
        catch (InvalidDataException ex)
        {
            SetDetailFailure(ex.Message);
        }
    }

    public void ClearSelectedSignal()
    {
        SelectedSignal = null;
        ErrorMessage = string.Empty;
    }

    public bool PrepareTradeReview()
    {
        if (SelectedSignal is null)
            return false;

        _tradeReviewContext.SelectedSignal = SelectedSignal;
        return true;
    }

    private void ApplyFilters()
    {
        var symbol = SymbolSearch.Trim();
        var now = DateTime.Now;

        var filtered = Signals.Where(signal =>
            (string.IsNullOrEmpty(symbol)
             || signal.Symbol.Contains(symbol, StringComparison.OrdinalIgnoreCase))
            && (SelectedDirectionFilter == "All"
                || signal.DirectionLabel.Equals(SelectedDirectionFilter, StringComparison.OrdinalIgnoreCase))
            && (SelectedStatusFilter == "All"
                || signal.StatusLabel.Equals(SelectedStatusFilter, StringComparison.OrdinalIgnoreCase))
            && MatchesDateFilter(signal.CreatedAt, SelectedDateFilter, now));

        FilteredSignals.Clear();
        foreach (var signal in filtered)
            FilteredSignals.Add(signal);

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasNoFilterResults));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private static bool MatchesDateFilter(DateTime createdAt, string filter, DateTime now)
    {
        var localCreatedAt = createdAt.ToLocalTime();
        return filter switch
        {
            "Today" => localCreatedAt.Date == now.Date,
            "Last 7 days" => localCreatedAt >= now.AddDays(-7),
            "Last 30 days" => localCreatedAt >= now.AddDays(-30),
            _ => true
        };
    }

    private static string FormatAge(DateTime createdAt)
    {
        var age = DateTime.UtcNow - createdAt.ToUniversalTime();
        if (age < TimeSpan.Zero || age < TimeSpan.FromMinutes(1))
            return "Just now";
        if (age < TimeSpan.FromHours(1))
            return $"{(int)age.TotalMinutes} min ago";
        if (age < TimeSpan.FromDays(1))
            return $"{(int)age.TotalHours} hr ago";
        return $"{(int)age.TotalDays} day(s) ago";
    }

    private void SetApiFailure(BackendApiException exception)
    {
        var status = exception.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "API · Authentication required",
            HttpStatusCode.Forbidden => "API · Access denied",
            HttpStatusCode.NotFound => "API · Endpoint not found",
            _ => $"API · Error {(int)exception.StatusCode}"
        };
        SetApiFailure(status, exception.Message);
    }

    private void SetApiFailure(string message)
    {
        SetApiFailure("API · Error", message);
    }

    private void SetApiFailure(string status, string message)
    {
        ApiStatusText = status;
        ApiStatusColor = Color.FromArgb("#FF626E");
        ErrorMessage = message;
        IsStale = Signals.Count > 0;
    }

    private void SetNetworkFailure(string message)
    {
        ApiStatusText = "API · Unavailable";
        ApiStatusColor = Color.FromArgb("#FF626E");
        ErrorMessage = message;
        IsStale = Signals.Count > 0;
    }

    private void SetDetailFailure(string message)
    {
        ApiStatusText = "API · Detail unavailable";
        ApiStatusColor = Color.FromArgb("#FF626E");
        ErrorMessage = message;
        IsStale = true;
    }
}
