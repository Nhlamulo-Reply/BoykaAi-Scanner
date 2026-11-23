using System.Collections.ObjectModel;
using System.Text.Json;
using Boyka.Mobile.Models.Trades;
using Boyka.Mobile.Services.Accounts;
using Boyka.Mobile.Services.Api;
using Boyka.Mobile.ViewModels.Base;

namespace Boyka.Mobile.ViewModels.Trade;

public sealed class TradeCentreViewModel : ObservableObject
{
    private readonly IBoykaApiClient _apiClient;
    private readonly ISelectedAccountStore _selectedAccountStore;
    private readonly List<TradeOrderDto> _accountOrders = [];
    private Guid? _loadedAccountId;
    private string _activeTab = "Pending";
    private TradeOrderDto? _selectedOrder;
    private bool _isLoading;
    private bool _isLoadingDetail;
    private string _errorMessage = string.Empty;
    private string _detailErrorMessage = string.Empty;
    private string _lastUpdatedText = "Trade history has not been loaded.";
    private string _orderDetailStatusText = string.Empty;
    private string _executionDetailsText = string.Empty;

    public ObservableCollection<TradeOrderDto> VisibleOrders { get; } = [];
    public ObservableCollection<TradeExecutionDto> Executions { get; } = [];
    public ObservableCollection<TradeTimelineStep> Timeline { get; } = [];

    public string ActiveTab
    {
        get => _activeTab;
        private set
        {
            if (SetProperty(ref _activeTab, value))
            {
                OnPropertyChanged(nameof(IsPendingTab));
                OnPropertyChanged(nameof(IsOpenTab));
                OnPropertyChanged(nameof(IsHistoryTab));
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(ShowOpenPositionsUnavailable));
                OnPropertyChanged(nameof(ShowOrderList));
            }
        }
    }

    public async Task RefreshOrdersAndSelectedOrderAsync(CancellationToken cancellationToken = default)
    {
        var selectedOrderId = SelectedOrder?.Id;
        await LoadOrdersAsync(cancellationToken);

        if (HasError || selectedOrderId is not Guid orderId)
            return;

        var updatedOrder = _accountOrders.FirstOrDefault(order => order.Id == orderId);
        if (updatedOrder is not null)
            await SelectOrderAsync(updatedOrder, cancellationToken);
    }

    public bool IsPendingTab => ActiveTab == "Pending";
    public bool IsOpenTab => ActiveTab == "Open";
    public bool IsHistoryTab => ActiveTab == "History";
    public bool HasSelectedOrder => SelectedOrder is not null;
    public bool HasOrders => VisibleOrders.Count > 0;
    public bool ShowOrderList => HasOrders && !HasSelectedOrder;
    public bool HasExecutions => Executions.Count > 0;
    public bool HasTimeline => Timeline.Count > 0;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasDetailError => !string.IsNullOrWhiteSpace(DetailErrorMessage);
    public bool ShowOpenPositionsUnavailable => IsOpenTab && !HasSelectedOrder;
    public bool ShowEmptyState => !IsLoading && !IsOpenTab && !HasSelectedOrder && !HasOrders && !HasError;
    public bool IsStale => HasError && _accountOrders.Count > 0;

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(RefreshButtonText));
                OnPropertyChanged(nameof(CanRefresh));
            }
        }
    }

    public bool IsLoadingDetail
    {
        get => _isLoadingDetail;
        private set => SetProperty(ref _isLoadingDetail, value);
    }

    public TradeOrderDto? SelectedOrder
    {
        get => _selectedOrder;
        private set
        {
            if (SetProperty(ref _selectedOrder, value))
            {
                OnPropertyChanged(nameof(HasSelectedOrder));
                OnPropertyChanged(nameof(ShowOrderList));
                OnPropertyChanged(nameof(CanRefresh));
                OnPropertyChanged(nameof(ShowOpenPositionsUnavailable));
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(OrderDetailTitle));
                OnPropertyChanged(nameof(OrderDetailSummary));
                OnPropertyChanged(nameof(OrderPricesText));
                OnPropertyChanged(nameof(OrderCreatedAtText));
            }
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
                OnPropertyChanged(nameof(IsStale));
                OnPropertyChanged(nameof(ShowEmptyState));
            }
        }
    }

    public string DetailErrorMessage
    {
        get => _detailErrorMessage;
        private set
        {
            if (SetProperty(ref _detailErrorMessage, value))
                OnPropertyChanged(nameof(HasDetailError));
        }
    }

    public string LastUpdatedText
    {
        get => _lastUpdatedText;
        private set => SetProperty(ref _lastUpdatedText, value);
    }

    public string OrderDetailStatusText
    {
        get => _orderDetailStatusText;
        private set => SetProperty(ref _orderDetailStatusText, value);
    }

    public string ExecutionDetailsText
    {
        get => _executionDetailsText;
        private set => SetProperty(ref _executionDetailsText, value);
    }

    public string OrderDetailTitle => SelectedOrder is null
        ? string.Empty
        : $"{SelectedOrder.DirectionLabel} {SelectedOrder.Symbol}";

    public string OrderDetailSummary => SelectedOrder is null
        ? string.Empty
        : $"{SelectedOrder.VolumeText} lot(s) · {SelectedOrder.DisplayStatus}";

    public string OrderPricesText => SelectedOrder is null
        ? string.Empty
        : $"Entry {SelectedOrder.EntryPrice} · SL {SelectedOrder.StopLoss} · TP {SelectedOrder.TakeProfit}";

    public string OrderCreatedAtText => SelectedOrder is null
        ? string.Empty
        : $"Created {SelectedOrder.CreatedAtText}";

    public string RefreshButtonText => IsLoading ? "Refreshing…" : "Refresh";
    public bool CanRefresh => !IsLoading && !HasSelectedOrder;

    public TradeCentreViewModel(IBoykaApiClient apiClient, ISelectedAccountStore selectedAccountStore)
    {
        _apiClient = apiClient;
        _selectedAccountStore = selectedAccountStore;
    }

    public async Task LoadOrdersAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoading)
            return;

        var accountId = _selectedAccountStore.SelectedAccountId;
        if (accountId is null)
        {
            _accountOrders.Clear();
            _loadedAccountId = null;
            CloseOrderDetails();
            RefreshVisibleOrders();
            ErrorMessage = "Select a trading account on Home to view its orders.";
            LastUpdatedText = "No account selected.";
            return;
        }

        if (_loadedAccountId != accountId)
        {
            _accountOrders.Clear();
            CloseOrderDetails();
            _loadedAccountId = accountId;
            RefreshVisibleOrders();
        }

        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            var orders = await _apiClient.GetTradeOrdersAsync(cancellationToken);
            _accountOrders.Clear();
            _accountOrders.AddRange(
                orders
                    .Where(order => order.TradingAccountId == accountId.Value)
                    .OrderByDescending(order => order.CreatedAt));

            RefreshVisibleOrders();
            LastUpdatedText = $"Updated {DateTime.Now:t}";
        }
        catch (BackendApiException ex)
        {
            SetLoadError($"Could not load trade history: {ex.Message}");
        }
        catch (HttpRequestException)
        {
            SetLoadError("Could not reach the API to load trade history.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (TaskCanceledException)
        {
            SetLoadError("Loading trade history timed out.");
        }
        catch (JsonException)
        {
            SetLoadError("The trade history response could not be read.");
        }
        catch (InvalidDataException ex)
        {
            SetLoadError(ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void ShowPending()
    {
        CloseOrderDetails();
        ActiveTab = "Pending";
        RefreshVisibleOrders();
    }

    public void ShowOpen()
    {
        CloseOrderDetails();
        ActiveTab = "Open";
        RefreshVisibleOrders();
    }

    public void ShowHistory()
    {
        CloseOrderDetails();
        ActiveTab = "History";
        RefreshVisibleOrders();
    }

    public async Task SelectOrderAsync(TradeOrderDto order, CancellationToken cancellationToken = default)
    {
        SelectedOrder = order;
        Executions.Clear();
        Timeline.Clear();
        DetailErrorMessage = string.Empty;
        OrderDetailStatusText = "Loading order details…";
        ExecutionDetailsText = string.Empty;
        OnPropertyChanged(nameof(HasExecutions));
        OnPropertyChanged(nameof(HasTimeline));
        IsLoadingDetail = true;

        try
        {
            SelectedOrder = await _apiClient.GetTradeOrderAsync(order.Id, cancellationToken);
            var executions = await _apiClient.GetTradeExecutionsAsync(order.Id, cancellationToken);
            foreach (var execution in executions.OrderBy(execution => execution.ExecutedAt))
                Executions.Add(execution);

            OrderDetailStatusText = GetOrderStatusText(SelectedOrder, Executions);
            ExecutionDetailsText = GetExecutionDetails(Executions);
            BuildTimeline(SelectedOrder, Executions);
            OnPropertyChanged(nameof(HasExecutions));
            OnPropertyChanged(nameof(HasTimeline));
        }
        catch (BackendApiException ex)
        {
            SetDetailError($"Could not load order details: {ex.Message}");
        }
        catch (HttpRequestException)
        {
            SetDetailError("Could not reach the API to load order details.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (TaskCanceledException)
        {
            SetDetailError("Loading order details timed out.");
        }
        catch (JsonException)
        {
            SetDetailError("The order detail response could not be read.");
        }
        catch (InvalidDataException ex)
        {
            SetDetailError(ex.Message);
        }
        finally
        {
            IsLoadingDetail = false;
        }
    }

    public void CloseOrderDetails()
    {
        SelectedOrder = null;
        Executions.Clear();
        Timeline.Clear();
        DetailErrorMessage = string.Empty;
        OrderDetailStatusText = string.Empty;
        ExecutionDetailsText = string.Empty;
        OnPropertyChanged(nameof(HasExecutions));
        OnPropertyChanged(nameof(HasTimeline));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private void RefreshVisibleOrders()
    {
        VisibleOrders.Clear();
        if (IsPendingTab)
        {
            foreach (var order in _accountOrders.Where(IsPending).OrderByDescending(order => order.CreatedAt))
                VisibleOrders.Add(order);
        }
        else if (IsHistoryTab)
        {
            foreach (var order in _accountOrders.Where(IsHistory).OrderByDescending(order => order.CreatedAt))
                VisibleOrders.Add(order);
        }

        OnPropertyChanged(nameof(HasOrders));
        OnPropertyChanged(nameof(ShowOrderList));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private void SetLoadError(string message)
    {
        ErrorMessage = _accountOrders.Count > 0
            ? $"{message} Showing previously loaded orders."
            : message;
    }

    private void SetDetailError(string message)
    {
        DetailErrorMessage = message;
        OrderDetailStatusText = SelectedOrder is null
            ? string.Empty
            : $"{SelectedOrder.DisplayStatus} · details unavailable";
    }

    private static bool IsPending(TradeOrderDto order) =>
        order.Status is TradeOrderStatus.Pending
            or TradeOrderStatus.Accepted
            or TradeOrderStatus.Queued
            or TradeOrderStatus.SentToMT5;

    private static bool IsHistory(TradeOrderDto order) =>
        order.Status is TradeOrderStatus.Rejected
            or TradeOrderStatus.Executed
            or TradeOrderStatus.Cancelled
            or TradeOrderStatus.Unknown;

    private static string GetOrderStatusText(
        TradeOrderDto? order,
        IEnumerable<TradeExecutionDto> executions)
    {
        var latestExecution = executions.OrderByDescending(execution => execution.ExecutedAt).FirstOrDefault();
        if (latestExecution is not null)
        {
            return latestExecution.ExecutionStatus switch
            {
                TradeExecutionStatus.Success => "FILLED · broker acknowledgement received",
                TradeExecutionStatus.PartiallyFilled => "PARTIALLY FILLED · broker acknowledgement received",
                TradeExecutionStatus.Rejected => "REJECTED by broker",
                TradeExecutionStatus.Failed => "FAILED at broker",
                TradeExecutionStatus.Pending => "Waiting for broker acknowledgement",
                _ => "Broker result is unknown"
            };
        }

        return order?.Status switch
        {
            TradeOrderStatus.Queued => "Queued for MT5 · not delivered or filled",
            TradeOrderStatus.SentToMT5 => "Delivered to MT5 · awaiting broker acknowledgement",
            TradeOrderStatus.Executed => "Backend reports executed, but no execution record was returned; not marked filled",
            TradeOrderStatus.Rejected => "Rejected · no execution record was returned",
            TradeOrderStatus.Cancelled => "Cancelled by the backend",
            _ => $"Backend status: {order?.DisplayStatus ?? "unknown"} · no fill confirmed"
        };
    }

    private static string GetExecutionDetails(IEnumerable<TradeExecutionDto> executions)
    {
        var latestExecution = executions.OrderByDescending(execution => execution.ExecutedAt).FirstOrDefault();
        if (latestExecution is null)
            return string.Empty;

        return $"Executed {latestExecution.ExecutedVolume} at {latestExecution.ExecutionPrice}"
            + (latestExecution.Mt5TicketNumber is long ticket ? $" · MT5 ticket {ticket}" : string.Empty)
            + (string.IsNullOrWhiteSpace(latestExecution.ErrorMessage) ? string.Empty : $" · {latestExecution.ErrorMessage}");
    }

    private void BuildTimeline(TradeOrderDto order, IReadOnlyCollection<TradeExecutionDto> executions)
    {
        var hasExecution = executions.Count > 0;
        var queued = order.Status is TradeOrderStatus.Queued or TradeOrderStatus.SentToMT5;
        var delivered = order.Status == TradeOrderStatus.SentToMT5;
        var validated = queued
            || order.Status is TradeOrderStatus.Accepted or TradeOrderStatus.Executed;

        Timeline.Add(new TradeTimelineStep
        {
            Title = "Created",
            Detail = "The backend created this order.",
            TimeText = order.CreatedAtText,
            IsConfirmed = true
        });
        Timeline.Add(new TradeTimelineStep
        {
            Title = "Validated",
            Detail = validated
                ? "The order reached a post-validation lifecycle state."
                : "A validation timestamp or result is not available from the API.",
            IsConfirmed = validated
        });
        Timeline.Add(new TradeTimelineStep
        {
            Title = "Queued for MT5",
            Detail = queued ? "The order was queued for the EA." : "Queue state has not been reported.",
            IsConfirmed = queued
        });
        Timeline.Add(new TradeTimelineStep
        {
            Title = "Delivered to MT5",
            Detail = delivered
                ? "Backend status or an execution record confirms delivery."
                : "Delivery is not reported by the current backend status.",
            IsConfirmed = delivered
        });

        if (hasExecution)
        {
            foreach (var execution in executions.OrderBy(execution => execution.ExecutedAt))
            {
                Timeline.Add(new TradeTimelineStep
                {
                    Title = execution.ExecutionStatus switch
                    {
                        TradeExecutionStatus.Success => "Filled",
                        TradeExecutionStatus.PartiallyFilled => "Partially filled",
                        TradeExecutionStatus.Rejected => "Rejected",
                        TradeExecutionStatus.Failed => "Failed",
                        TradeExecutionStatus.Pending => "Broker acknowledgement pending",
                        _ => "Broker result unknown"
                    },
                    Detail = string.IsNullOrWhiteSpace(execution.ErrorMessage)
                        ? $"Execution record reported by the backend: {execution.ExecutionStatus}."
                        : execution.ErrorMessage,
                    TimeText = execution.ExecutedAt.ToLocalTime().ToString("g"),
                    IsConfirmed = true,
                    IsWarning = execution.ExecutionStatus is TradeExecutionStatus.Rejected
                        or TradeExecutionStatus.Failed
                        or TradeExecutionStatus.Pending
                        or TradeExecutionStatus.Unknown
                });
            }
        }
        else
        {
            Timeline.Add(new TradeTimelineStep
            {
                Title = "Execution result",
                Detail = order.Status == TradeOrderStatus.Executed
                    ? "The backend reports Executed, but no execution record is available. Fill is unconfirmed."
                    : "No execution record has been returned.",
                IsConfirmed = false,
                IsWarning = order.Status == TradeOrderStatus.Executed
            });
        }
    }
}
