using System.Globalization;
using System.Net;
using System.Text.Json;
using Boyka.Mobile.Models.Accounts;
using Boyka.Mobile.Models.Risk;
using Boyka.Mobile.Models.Signals;
using Boyka.Mobile.Models.Trades;
using Boyka.Mobile.Services.Accounts;
using Boyka.Mobile.Services.Api;
using Boyka.Mobile.Services.Trades;
using Boyka.Mobile.ViewModels.Base;

namespace Boyka.Mobile.ViewModels.Trade;

public sealed class TradePageViewModel : ObservableObject
{
    private readonly IBoykaApiClient _apiClient;
    private readonly IBackendEndpointProvider _endpointProvider;
    private readonly ISelectedAccountStore _selectedAccountStore;
    private readonly ITradeReviewContext _tradeReviewContext;
    private readonly TradeCentreViewModel _tradeCentreViewModel;
    private TradeSignalDto? _reviewSignal;
    private TradingAccountDto? _selectedAccount;
    private RiskProfileDto? _riskProfile;
    private TradeOrderDto? _queuedOrder;
    private TradeExecutionDto? _latestExecution;
    private bool _isLoading;
    private bool _isSubmitting;
    private bool _isRefreshingOrderStatus;
    private bool _hasUncertainSubmission;
    private bool _riskProfileLoadFailed;
    private bool _isShowingTradeCentre;
    private string _volumeText = string.Empty;
    private string _entryPriceInput = string.Empty;
    private string _stopLossInput = string.Empty;
    private string _takeProfitInput = string.Empty;
    private string _accountMessage = "Choose a trading account on Home before approval.";
    private string _riskMessage = "Risk limits have not been loaded.";
    private string _errorMessage = string.Empty;
    private string _orderStatusMessage = string.Empty;
    private string _submissionMessage = string.Empty;
    private string _decisionMessage = string.Empty;

    public TradeSignalDto? ReviewSignal
    {
        get => _reviewSignal;
        private set
        {
            if (SetProperty(ref _reviewSignal, value))
            {
                OnPropertyChanged(nameof(HasReviewSignal));
                OnPropertyChanged(nameof(HasNoReviewSignal));
                OnPropertyChanged(nameof(IsShowingTradeCentre));
                OnPropertyChanged(nameof(IsShowingReview));
                OnPropertyChanged(nameof(PageTitle));
                OnPropertyChanged(nameof(PageSubtitle));
                OnPropertyChanged(nameof(DirectionColor));
                OnPropertyChanged(nameof(EntryPriceText));
                OnPropertyChanged(nameof(StopLossText));
                OnPropertyChanged(nameof(TakeProfitText));
                OnPropertyChanged(nameof(ApprovalSummary));
                OnPropertyChanged(nameof(CanApprove));
                OnPropertyChanged(nameof(CanEditOrder));
                OnPropertyChanged(nameof(CanReject));
                OnPropertyChanged(nameof(ExitReviewButtonText));
            }
        }
    }

    public bool HasReviewSignal => ReviewSignal is not null;
    public bool HasNoReviewSignal => ReviewSignal is null;
    public bool IsShowingTradeCentre => ReviewSignal is null || _isShowingTradeCentre;
    public bool IsShowingReview => ReviewSignal is not null && !_isShowingTradeCentre;
    public string PageTitle => IsShowingTradeCentre ? "Trade centre" : "Trade review";
    public string PageSubtitle => IsShowingTradeCentre
        ? "Review queued orders and backend-reported execution history."
        : "Check the account and order details. Nothing is sent without your confirmation.";
    public TradeCentreViewModel TradeCentre => _tradeCentreViewModel;

    public TradingAccountDto? SelectedAccount
    {
        get => _selectedAccount;
        private set
        {
            if (SetProperty(ref _selectedAccount, value))
            {
                OnPropertyChanged(nameof(HasSelectedAccount));
                OnPropertyChanged(nameof(AccountModeText));
                OnPropertyChanged(nameof(AccountModeColor));
                OnPropertyChanged(nameof(AccountNameText));
                OnPropertyChanged(nameof(AccountDetailsText));
                OnPropertyChanged(nameof(IsLiveAccount));
                OnPropertyChanged(nameof(CanApprove));
                OnPropertyChanged(nameof(CanEditOrder));
                OnPropertyChanged(nameof(CanReject));
                OnPropertyChanged(nameof(ApprovalSummary));
            }
        }
    }

    public RiskProfileDto? RiskProfile
    {
        get => _riskProfile;
        private set
        {
            if (SetProperty(ref _riskProfile, value))
            {
                OnPropertyChanged(nameof(HasRiskProfile));
                OnPropertyChanged(nameof(RiskLimitsText));
                OnPropertyChanged(nameof(CanApprove));
            }
        }
    }

    public TradeOrderDto? QueuedOrder
    {
        get => _queuedOrder;
        private set
        {
            if (SetProperty(ref _queuedOrder, value))
            {
                OnPropertyChanged(nameof(HasQueuedOrder));
                OnPropertyChanged(nameof(CanRefreshOrderStatus));
                OnPropertyChanged(nameof(CanApprove));
                OnPropertyChanged(nameof(CanReject));
                OnPropertyChanged(nameof(ExitReviewButtonText));
            }
        }
    }

    public TradeExecutionDto? LatestExecution
    {
        get => _latestExecution;
        private set
        {
            if (SetProperty(ref _latestExecution, value))
            {
                OnPropertyChanged(nameof(ExecutionStatusText));
                OnPropertyChanged(nameof(ExecutionDetailsText));
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
                NotifyActionStates();
        }
    }

    public bool IsSubmitting
    {
        get => _isSubmitting;
        private set
        {
            if (SetProperty(ref _isSubmitting, value))
            {
                OnPropertyChanged(nameof(SubmitButtonText));
                NotifyActionStates();
            }
        }
    }

    public bool IsRefreshingOrderStatus
    {
        get => _isRefreshingOrderStatus;
        private set
        {
            if (SetProperty(ref _isRefreshingOrderStatus, value))
            {
                OnPropertyChanged(nameof(RefreshStatusButtonText));
                OnPropertyChanged(nameof(CanRefreshOrderStatus));
            }
        }
    }

    public bool HasUncertainSubmission
    {
        get => _hasUncertainSubmission;
        private set
        {
            if (SetProperty(ref _hasUncertainSubmission, value))
            {
                OnPropertyChanged(nameof(CanApprove));
                OnPropertyChanged(nameof(CanReject));
                OnPropertyChanged(nameof(CanEditOrder));
                OnPropertyChanged(nameof(HasUncertainOutcome));
            }
        }
    }

    public string VolumeText
    {
        get => _volumeText;
        set
        {
            if (SetProperty(ref _volumeText, value))
                OnPropertyChanged(nameof(ApprovalSummary));
        }
    }

    public string EntryPriceInput
    {
        get => _entryPriceInput;
        set
        {
            if (SetProperty(ref _entryPriceInput, value))
                OnPropertyChanged(nameof(ApprovalSummary));
        }
    }

    public string StopLossInput
    {
        get => _stopLossInput;
        set
        {
            if (SetProperty(ref _stopLossInput, value))
                OnPropertyChanged(nameof(ApprovalSummary));
        }
    }

    public string TakeProfitInput
    {
        get => _takeProfitInput;
        set
        {
            if (SetProperty(ref _takeProfitInput, value))
                OnPropertyChanged(nameof(ApprovalSummary));
        }
    }

    public bool IsBusy => IsLoading || IsSubmitting || IsRefreshingOrderStatus;
    public bool HasSelectedAccount => SelectedAccount is not null;
    public bool IsLiveAccount => SelectedAccount is { IsDemo: false };
    public bool HasRiskProfile => RiskProfile is not null;
    public bool HasQueuedOrder => QueuedOrder is not null;
    public bool HasLatestExecution => LatestExecution is not null;
    public bool ShouldMonitorTradeStatus =>
        IsShowingTradeCentre
        || QueuedOrder?.Status is TradeOrderStatus.Pending
            or TradeOrderStatus.Accepted
            or TradeOrderStatus.Queued
            or TradeOrderStatus.SentToMT5
        || (QueuedOrder?.Status == TradeOrderStatus.Executed && LatestExecution is null)
        || LatestExecution?.ExecutionStatus is TradeExecutionStatus.Pending or TradeExecutionStatus.Unknown;
    public bool HasUncertainOutcome => HasUncertainSubmission;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasOrderStatusMessage => !string.IsNullOrWhiteSpace(OrderStatusMessage);
    public bool HasSubmissionMessage => !string.IsNullOrWhiteSpace(SubmissionMessage);
    public bool HasDecisionMessage => !string.IsNullOrWhiteSpace(DecisionMessage);

    public bool CanApprove =>
        ReviewSignal is { Status: SignalStatus.Pending or SignalStatus.Active }
        && SelectedAccount is { IsDemo: true, IsActive: true }
        && _endpointProvider.IsConfigured
        && !IsBusy
        && !HasQueuedOrder
        && !HasUncertainSubmission
        && !_riskProfileLoadFailed
        && (_selectedAccountStore.SelectedAccountId == SelectedAccount.Id);

    public bool CanEditOrder =>
        HasReviewSignal
        && SelectedAccount is { IsDemo: true, IsActive: true }
        && !IsBusy
        && !HasUncertainSubmission
        && !HasQueuedOrder;

    public bool CanReject => HasReviewSignal && !IsBusy && !HasQueuedOrder && !HasUncertainSubmission;
    public bool CanRefreshOrderStatus => HasQueuedOrder && !IsRefreshingOrderStatus && !IsSubmitting;

    public string AccountModeText => SelectedAccount is null
        ? "ACCOUNT REQUIRED"
        : SelectedAccount.IsDemo ? "DEMO" : "LIVE";

    public Color AccountModeColor => SelectedAccount switch
    {
        { IsDemo: true } => Color.FromArgb("#35C98A"),
        { IsDemo: false } => Color.FromArgb("#FF626E"),
        _ => Color.FromArgb("#F5B95F")
    };

    public string AccountNameText => SelectedAccount?.AccountName ?? "No account selected";

    public string AccountDetailsText => SelectedAccount is null
        ? _accountMessage
        : $"{SelectedAccount.BrokerName} · {SelectedAccount.ServerName} · {SelectedAccount.AccountNumberMasked}";

    public string RiskLimitsText => RiskProfile switch
    {
        null => _riskMessage,
        { IsEnabled: true } profile =>
            $"Enabled · risk {profile.RiskPercentage.ToString("0.##", CultureInfo.CurrentCulture)}% · max lot {profile.MaximumLotSize.ToString("0.########", CultureInfo.CurrentCulture)} · max open {profile.MaximumOpenPositions} · max daily loss {profile.MaximumDailyLoss.ToString("0.########", CultureInfo.CurrentCulture)} {SelectedAccount?.AccountCurrency}",
        { IsEnabled: false } profile =>
            $"Profile disabled · configured max lot {profile.MaximumLotSize.ToString("0.########", CultureInfo.CurrentCulture)} · max open {profile.MaximumOpenPositions} · max daily loss {profile.MaximumDailyLoss.ToString("0.########", CultureInfo.CurrentCulture)} {SelectedAccount?.AccountCurrency}"
    };

    public string CommandExpiryText =>
        "The queue response does not include an expiry time. Check the backend's MT5 command expiry setting.";

    public string EntryPriceText => ReviewSignal?.EntryPriceText ?? string.Empty;
    public string StopLossText => ReviewSignal?.StopLossText ?? string.Empty;
    public string TakeProfitText => ReviewSignal?.TakeProfitText ?? string.Empty;

    public Color DirectionColor => ReviewSignal?.DirectionColor ?? Color.FromArgb("#9AA9BA");

    public string SubmitButtonText => IsSubmitting ? "Sending…" : "Approve & send to MT5";
    public string RefreshStatusButtonText => IsRefreshingOrderStatus ? "Refreshing…" : "Refresh order status";
    public string ExitReviewButtonText => HasQueuedOrder ? "Back to signals" : "Cancel review";

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public string OrderStatusMessage
    {
        get => _orderStatusMessage;
        private set
        {
            if (SetProperty(ref _orderStatusMessage, value))
                OnPropertyChanged(nameof(HasOrderStatusMessage));
        }
    }

    public string SubmissionMessage
    {
        get => _submissionMessage;
        private set
        {
            if (SetProperty(ref _submissionMessage, value))
                OnPropertyChanged(nameof(HasSubmissionMessage));
        }
    }

    public string DecisionMessage
    {
        get => _decisionMessage;
        private set
        {
            if (SetProperty(ref _decisionMessage, value))
                OnPropertyChanged(nameof(HasDecisionMessage));
        }
    }

    public string ExecutionStatusText => LatestExecution?.ExecutionStatus switch
    {
        TradeExecutionStatus.Success => "FILLED · broker acknowledgement received",
        TradeExecutionStatus.PartiallyFilled => "PARTIALLY FILLED · broker acknowledgement received",
        TradeExecutionStatus.Rejected => "REJECTED by broker",
        TradeExecutionStatus.Failed => "FAILED at broker",
        TradeExecutionStatus.Pending => "Waiting for broker acknowledgement",
        TradeExecutionStatus.Unknown => "Broker result is unknown",
        _ => string.Empty
    };

    public string ExecutionDetailsText => LatestExecution is null
        ? string.Empty
        : $"Executed {LatestExecution.ExecutedVolume.ToString("0.########", CultureInfo.CurrentCulture)} at {LatestExecution.ExecutionPrice.ToString("0.########", CultureInfo.CurrentCulture)}"
          + (LatestExecution.Mt5TicketNumber is long ticket ? $" · MT5 ticket {ticket}" : string.Empty)
          + (string.IsNullOrWhiteSpace(LatestExecution.ErrorMessage) ? string.Empty : $" · {LatestExecution.ErrorMessage}");

    public string ApprovalSummary => ReviewSignal is null || SelectedAccount is null
        ? string.Empty
        : $"{ReviewSignal.DirectionLabel} {VolumeText} lot(s) of {ReviewSignal.Symbol} for {SelectedAccount.AccountName} ({AccountModeText}). Entry {EntryPriceInput}, stop {StopLossInput}, target {TakeProfitInput}. This queues a command for MT5; it does not confirm a fill.";

    public Color OrderStatusColor => LatestExecution?.ExecutionStatus switch
    {
        TradeExecutionStatus.Success => Color.FromArgb("#35C98A"),
        TradeExecutionStatus.PartiallyFilled => Color.FromArgb("#F5B95F"),
        TradeExecutionStatus.Rejected or TradeExecutionStatus.Failed => Color.FromArgb("#FF626E"),
        _ => Color.FromArgb("#55D6E8")
    };

    public TradePageViewModel(
        IBoykaApiClient apiClient,
        IBackendEndpointProvider endpointProvider,
        ISelectedAccountStore selectedAccountStore,
        ITradeReviewContext tradeReviewContext,
        TradeCentreViewModel tradeCentreViewModel)
    {
        _apiClient = apiClient;
        _endpointProvider = endpointProvider;
        _selectedAccountStore = selectedAccountStore;
        _tradeReviewContext = tradeReviewContext;
        _tradeCentreViewModel = tradeCentreViewModel;
    }

    public async Task LoadReviewSignalAsync(CancellationToken cancellationToken = default)
    {
        var nextSignal = _tradeReviewContext.SelectedSignal;
        var signalChanged = nextSignal?.Id != ReviewSignal?.Id;

        ReviewSignal = nextSignal;
        DecisionMessage = string.Empty;
        ErrorMessage = string.Empty;

        if (signalChanged)
        {
            _isShowingTradeCentre = false;
            OnPropertyChanged(nameof(IsShowingTradeCentre));
            OnPropertyChanged(nameof(IsShowingReview));
            OnPropertyChanged(nameof(PageTitle));
            OnPropertyChanged(nameof(PageSubtitle));
            VolumeText = string.Empty;
            EntryPriceInput = nextSignal?.EntryPriceText ?? string.Empty;
            StopLossInput = nextSignal?.StopLossText ?? string.Empty;
            TakeProfitInput = nextSignal?.TakeProfitText ?? string.Empty;
            QueuedOrder = null;
            LatestExecution = null;
            OrderStatusMessage = string.Empty;
            SubmissionMessage = string.Empty;
            HasUncertainSubmission = false;
        }

        HasUncertainSubmission =
            nextSignal is not null
            && _tradeReviewContext.UncertainSignalId == nextSignal.Id;

        await LoadSelectedAccountAsync(cancellationToken);
        if (IsShowingTradeCentre)
            await TradeCentre.LoadOrdersAsync(cancellationToken);
    }

    public async Task ShowTradeCentreAsync(CancellationToken cancellationToken = default)
    {
        _isShowingTradeCentre = true;
        OnPropertyChanged(nameof(IsShowingTradeCentre));
        OnPropertyChanged(nameof(IsShowingReview));
        OnPropertyChanged(nameof(PageTitle));
        OnPropertyChanged(nameof(PageSubtitle));
        await TradeCentre.LoadOrdersAsync(cancellationToken);
    }

    public async Task RefreshTradeStatusAsync(CancellationToken cancellationToken = default)
    {
        if (!ShouldMonitorTradeStatus)
            return;

        if (IsShowingTradeCentre)
            await TradeCentre.RefreshOrdersAndSelectedOrderAsync(cancellationToken);
        else if (HasQueuedOrder)
            await RefreshOrderStatusAsync(cancellationToken);
    }

    public void ShowTradeReview()
    {
        if (ReviewSignal is null)
            return;

        _isShowingTradeCentre = false;
        OnPropertyChanged(nameof(IsShowingTradeCentre));
        OnPropertyChanged(nameof(IsShowingReview));
        OnPropertyChanged(nameof(PageTitle));
        OnPropertyChanged(nameof(PageSubtitle));
    }

    public string? ValidateForApproval()
    {
        if (ReviewSignal is null)
            return "Select a signal before reviewing a trade.";

        if (SelectedAccount is null)
            return "Select a trading account on Home before approval.";

        if (_selectedAccountStore.SelectedAccountId != SelectedAccount.Id)
            return "The selected account changed. Return to Home and select the account you intend to use.";

        if (!SelectedAccount.IsActive)
            return "This trading account is inactive and cannot receive orders.";

        if (!SelectedAccount.IsDemo)
            return "Live trading is unavailable in the mobile app. Select a demo account.";

        if (!_endpointProvider.IsConfigured)
            return "Set a valid API base URL in Profile before sending a trade.";

        if (_riskProfileLoadFailed)
            return "Risk limits could not be loaded. Refresh the review before approving this trade.";

        if (HasUncertainSubmission)
            return "The previous queue result is uncertain. Check the backend before attempting another submission.";

        if (string.IsNullOrWhiteSpace(ReviewSignal.Symbol) || ReviewSignal.Symbol.Length > 20)
            return "The signal symbol is missing or exceeds the API's 20-character limit.";

        if (ReviewSignal.Direction is not (SignalDirection.Buy or SignalDirection.Sell))
            return "The signal direction is not supported.";

        if (ReviewSignal.Status is not (SignalStatus.Pending or SignalStatus.Active))
            return "Only pending or active signals can be reviewed for a new order.";

        if (!TryParseDecimal(VolumeText, out var volume) || volume < 0.01m)
            return "Enter a volume of at least 0.01 lots.";

        if (volume > 100m)
            return "Volume cannot exceed 100 lots.";

        if (!TryParseDecimal(EntryPriceInput, out var entryPrice) || entryPrice <= 0m)
            return "Enter a valid positive entry price.";

        if (!TryParseDecimal(StopLossInput, out var stopLoss) || stopLoss <= 0m)
            return "Enter a valid positive stop-loss price.";

        if (!TryParseDecimal(TakeProfitInput, out var takeProfit) || takeProfit <= 0m)
            return "Enter a valid positive take-profit price.";

        if (ReviewSignal.Direction == SignalDirection.Buy
            && (stopLoss >= entryPrice || takeProfit <= entryPrice))
        {
            return "For a Buy, stop loss must be below entry and take profit above entry.";
        }

        if (ReviewSignal.Direction == SignalDirection.Sell
            && (stopLoss <= entryPrice || takeProfit >= entryPrice))
        {
            return "For a Sell, stop loss must be above entry and take profit below entry.";
        }

        if (RiskProfile is { IsEnabled: true } profile && volume > profile.MaximumLotSize)
            return $"Volume exceeds the enabled account limit of {profile.MaximumLotSize.ToString("0.########", CultureInfo.CurrentCulture)} lots.";

        return null;
    }

    public async Task ApproveAndQueueAsync(CancellationToken cancellationToken = default)
    {
        var validationError = ValidateForApproval();
        if (validationError is not null)
        {
            ErrorMessage = validationError;
            return;
        }

        if (ReviewSignal is null
            || SelectedAccount is null
            || !TryParseDecimal(VolumeText, out var volume)
            || !TryParseDecimal(EntryPriceInput, out var entryPrice)
            || !TryParseDecimal(StopLossInput, out var stopLoss)
            || !TryParseDecimal(TakeProfitInput, out var takeProfit))
        {
            ErrorMessage = "The trade values changed before submission. Review them and try again.";
            return;
        }

        IsSubmitting = true;
        ErrorMessage = string.Empty;
        OrderStatusMessage = string.Empty;
        SubmissionMessage = string.Empty;

        var request = QueueMt5TradeRequest.From(
            SelectedAccount.Id,
            ReviewSignal,
            volume,
            entryPrice,
            stopLoss,
            takeProfit);

        var queueSucceeded = false;
        try
        {
            QueuedOrder = await _apiClient.QueueMt5TradeAsync(request, cancellationToken);
            SubmissionMessage = "Queued for MT5. This is not a broker fill.";
            OrderStatusMessage = $"Order {QueuedOrder.Id:D} · {QueuedOrder.DisplayStatus}";
            queueSucceeded = true;
        }
        catch (BackendApiException ex) when ((int)ex.StatusCode >= 500)
        {
            MarkSubmissionUncertain(
                "The API returned a server error while queueing. The order may have been saved; check backend trade history before attempting another submission.");
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = ex.Message;
            SubmissionMessage = "The API rejected the request. No queued status was confirmed.";
        }
        catch (HttpRequestException)
        {
            MarkSubmissionUncertain(
                "The connection failed while queueing. The API may have accepted the order; check backend trade history before attempting another submission.");
        }
        catch (TaskCanceledException)
        {
            MarkSubmissionUncertain(
                "The queue request timed out. The API may have accepted the order; check backend trade history before attempting another submission.");
        }
        catch (JsonException)
        {
            MarkSubmissionUncertain(
                "The queue response could not be read. The API may have accepted the order; check backend trade history before attempting another submission.");
        }
        catch (InvalidDataException)
        {
            MarkSubmissionUncertain(
                "The queue response was incomplete. The API may have accepted the order; check backend trade history before attempting another submission.");
        }
        finally
        {
            IsSubmitting = false;
        }

        if (queueSucceeded)
            await RefreshOrderStatusAsync(cancellationToken);
    }

    public async Task RefreshOrderStatusAsync(CancellationToken cancellationToken = default)
    {
        if (QueuedOrder is null || IsRefreshingOrderStatus)
            return;

        IsRefreshingOrderStatus = true;
        ErrorMessage = string.Empty;

        try
        {
            await RefreshOrderStatusCoreAsync(cancellationToken);
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = $"Could not refresh order status: {ex.Message}";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Could not reach the API to refresh order status.";
        }
        catch (JsonException)
        {
            ErrorMessage = "The order status response could not be read.";
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "Refreshing order status timed out.";
        }
        catch (InvalidDataException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsRefreshingOrderStatus = false;
        }
    }

    public void CancelReview()
    {
        if (HasQueuedOrder)
            return;

        _tradeReviewContext.SelectedSignal = null;
        ReviewSignal = null;
    }

    public void RejectLocally()
    {
        if (!CanReject)
            return;

        DecisionMessage = "Dismissed on this device only. The backend has no signal-reject endpoint, so the signal remains unchanged there.";
        _tradeReviewContext.SelectedSignal = null;
        ReviewSignal = null;
    }

    public void ConfirmUncertainOutcomeChecked()
    {
        _tradeReviewContext.UncertainSignalId = null;
        HasUncertainSubmission = false;
        ErrorMessage = string.Empty;
        SubmissionMessage = "Retry unlocked after you confirmed the backend has no matching order.";
    }

    private async Task LoadSelectedAccountAsync(CancellationToken cancellationToken)
    {
        var accountId = _selectedAccountStore.SelectedAccountId;
        if (accountId is null)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = "Choose a trading account on Home before approval.";
            OnPropertyChanged(nameof(AccountDetailsText));
            _riskMessage = "Risk limits are not available without an account.";
            OnPropertyChanged(nameof(RiskLimitsText));
            return;
        }

        if (!_endpointProvider.IsConfigured)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = "Set the API base URL in Profile before loading the account.";
            OnPropertyChanged(nameof(AccountDetailsText));
            _riskMessage = "Risk limits could not be loaded.";
            OnPropertyChanged(nameof(RiskLimitsText));
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;
        SetRiskProfileLoadFailed(true);

        try
        {
            SelectedAccount = await _apiClient.GetAccountAsync(accountId.Value, cancellationToken);
            _accountMessage = string.Empty;
            OnPropertyChanged(nameof(AccountDetailsText));

            try
            {
                RiskProfile = await _apiClient.GetRiskProfileAsync(accountId.Value, cancellationToken);
                SetRiskProfileLoadFailed(false);
                _riskMessage = RiskProfile is null
                    ? "No risk profile is configured for this account."
                    : string.Empty;
                OnPropertyChanged(nameof(RiskLimitsText));
            }
            catch (BackendApiException ex)
            {
                RiskProfile = null;
                SetRiskProfileLoadFailed(true);
                _riskMessage = $"Risk limits unavailable: {ex.Message}";
                OnPropertyChanged(nameof(RiskLimitsText));
            }
            catch (HttpRequestException)
            {
                RiskProfile = null;
                SetRiskProfileLoadFailed(true);
                _riskMessage = "Could not reach the API for risk limits.";
                OnPropertyChanged(nameof(RiskLimitsText));
            }
            catch (TaskCanceledException)
            {
                RiskProfile = null;
                SetRiskProfileLoadFailed(true);
                _riskMessage = "Loading risk limits timed out.";
                OnPropertyChanged(nameof(RiskLimitsText));
            }
            catch (JsonException)
            {
                RiskProfile = null;
                SetRiskProfileLoadFailed(true);
                _riskMessage = "The risk profile response could not be read.";
                OnPropertyChanged(nameof(RiskLimitsText));
            }
            catch (InvalidDataException ex)
            {
                RiskProfile = null;
                SetRiskProfileLoadFailed(true);
                _riskMessage = ex.Message;
                OnPropertyChanged(nameof(RiskLimitsText));
            }
        }
        catch (BackendApiException ex)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = $"Account unavailable: {ex.Message}";
            _riskMessage = "Risk limits could not be loaded.";
            ErrorMessage = _accountMessage;
            OnPropertyChanged(nameof(AccountDetailsText));
            OnPropertyChanged(nameof(RiskLimitsText));
        }
        catch (HttpRequestException)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = "Could not reach the API to load the selected account.";
            _riskMessage = "Risk limits could not be loaded.";
            ErrorMessage = _accountMessage;
            OnPropertyChanged(nameof(AccountDetailsText));
            OnPropertyChanged(nameof(RiskLimitsText));
        }
        catch (TaskCanceledException)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = "Loading the selected account timed out.";
            _riskMessage = "Risk limits could not be loaded.";
            ErrorMessage = _accountMessage;
            OnPropertyChanged(nameof(AccountDetailsText));
            OnPropertyChanged(nameof(RiskLimitsText));
        }
        catch (JsonException)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = "The selected account response could not be read.";
            _riskMessage = "Risk limits could not be loaded.";
            ErrorMessage = _accountMessage;
            OnPropertyChanged(nameof(AccountDetailsText));
            OnPropertyChanged(nameof(RiskLimitsText));
        }
        catch (InvalidDataException ex)
        {
            SelectedAccount = null;
            RiskProfile = null;
            _accountMessage = ex.Message;
            _riskMessage = "Risk limits could not be loaded.";
            ErrorMessage = _accountMessage;
            OnPropertyChanged(nameof(AccountDetailsText));
            OnPropertyChanged(nameof(RiskLimitsText));
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RefreshOrderStatusCoreAsync(CancellationToken cancellationToken)
    {
        if (QueuedOrder is null)
            return;

        var updatedOrder = await _apiClient.GetTradeOrderAsync(QueuedOrder.Id, cancellationToken);
        var executions = await _apiClient.GetTradeExecutionsAsync(QueuedOrder.Id, cancellationToken);
        QueuedOrder = updatedOrder;
        LatestExecution = executions
            .OrderByDescending(execution => execution.ExecutedAt)
            .FirstOrDefault();

        OrderStatusMessage = LatestExecution is not null
            ? ExecutionStatusText
            : updatedOrder.Status switch
            {
                TradeOrderStatus.Queued => "Queued for MT5 · waiting for the EA. Not filled.",
                TradeOrderStatus.SentToMT5 => "Delivered to MT5 · waiting for broker acknowledgement. Not filled.",
                TradeOrderStatus.Rejected => "Rejected · no successful broker fill was reported.",
                TradeOrderStatus.Cancelled => "Cancelled by the backend.",
                TradeOrderStatus.Executed => "Backend reports execution, but no execution record was returned. Not marked filled.",
                _ => $"Backend status: {updatedOrder.DisplayStatus}. No broker fill is confirmed."
            };

        SubmissionMessage = LatestExecution is null
            ? "Status refreshed from the backend. Queued or delivered does not mean filled."
            : "Execution result received from the backend.";
    }

    private void MarkSubmissionUncertain(string message)
    {
        if (ReviewSignal is not null)
            _tradeReviewContext.UncertainSignalId = ReviewSignal.Id;

        HasUncertainSubmission = true;
        ErrorMessage = message;
        SubmissionMessage = "Submission outcome unknown. Automatic retry is blocked.";
    }

    private void SetRiskProfileLoadFailed(bool value)
    {
        if (_riskProfileLoadFailed == value)
            return;

        _riskProfileLoadFailed = value;
        OnPropertyChanged(nameof(CanApprove));
    }

    private static bool TryParseDecimal(string value, out decimal result)
    {
        const NumberStyles styles =
            NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowLeadingWhite
            | NumberStyles.AllowTrailingWhite;
        return decimal.TryParse(value, styles, CultureInfo.CurrentCulture, out result)
            || decimal.TryParse(value, styles, CultureInfo.InvariantCulture, out result);
    }

    private void NotifyActionStates()
    {
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(CanApprove));
        OnPropertyChanged(nameof(CanEditOrder));
        OnPropertyChanged(nameof(CanReject));
        OnPropertyChanged(nameof(CanRefreshOrderStatus));
    }
}
