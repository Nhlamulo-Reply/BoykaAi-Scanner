using Boyka.Mobile.Models.Trades;
using Boyka.Mobile.ViewModels.Trade;

namespace Boyka.Mobile.Views;

public partial class TradePage : ContentPage
{
	private static readonly TimeSpan TradeRefreshInterval = TimeSpan.FromSeconds(30);
	private readonly TradePageViewModel _viewModel;
	private CancellationTokenSource? _tradeRefreshCancellation;

	public TradePage(TradePageViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.LoadReviewSignalAsync();
		StartTradeStatusRefresh();
	}

	protected override void OnDisappearing()
	{
		_tradeRefreshCancellation?.Cancel();
		_tradeRefreshCancellation?.Dispose();
		_tradeRefreshCancellation = null;
		base.OnDisappearing();
	}

	private async void OnApproveClicked(object? sender, EventArgs e)
	{
		var validationError = _viewModel.ValidateForApproval();
		if (validationError is not null)
		{
			await DisplayAlertAsync("Review required", validationError, "OK");
			return;
		}

		var confirmed = await DisplayAlertAsync(
			"Confirm demo order",
			$"{_viewModel.ApprovalSummary}\n\nMarket price may change before the EA executes the command.",
			"Approve & send",
			"Cancel");

		if (confirmed)
		{
			await _viewModel.ApproveAndQueueAsync();
			StartTradeStatusRefresh();
		}
	}

	private async void OnRejectClicked(object? sender, EventArgs e)
	{
		var confirmed = await DisplayAlertAsync(
			"Reject this signal?",
			"The backend has no signal-reject endpoint. This only dismisses the review on this device; the signal remains unchanged on the server.",
			"Dismiss locally",
			"Keep reviewing");

		if (!confirmed)
			return;

		_viewModel.RejectLocally();
		await Shell.Current.GoToAsync("//signals");
	}

	private async void OnCancelReviewClicked(object? sender, EventArgs e)
	{
		_viewModel.CancelReview();
		await Shell.Current.GoToAsync("//signals");
	}

	private async void OnRefreshOrderStatusClicked(object? sender, EventArgs e)
	{
		await _viewModel.RefreshOrderStatusAsync();
	}

	private async void OnShowTradeCentreClicked(object? sender, EventArgs e)
	{
		await _viewModel.ShowTradeCentreAsync();
		StartTradeStatusRefresh();
	}

	private void OnBackToReviewClicked(object? sender, EventArgs e)
	{
		_viewModel.ShowTradeReview();
	}

	private async void OnRefreshTradesClicked(object? sender, EventArgs e)
	{
		await _viewModel.TradeCentre.LoadOrdersAsync();
	}

	private void OnPendingTradesClicked(object? sender, EventArgs e)
	{
		_viewModel.TradeCentre.ShowPending();
	}

	private void OnOpenTradesClicked(object? sender, EventArgs e)
	{
		_viewModel.TradeCentre.ShowOpen();
	}

	private void OnHistoryTradesClicked(object? sender, EventArgs e)
	{
		_viewModel.TradeCentre.ShowHistory();
	}

	private async void OnTradeOrderTapped(object? sender, TappedEventArgs e)
	{
		if (sender is BindableObject { BindingContext: TradeOrderDto order })
			await _viewModel.TradeCentre.SelectOrderAsync(order);
	}

	private void OnBackToTradeListClicked(object? sender, EventArgs e)
	{
		_viewModel.TradeCentre.CloseOrderDetails();
	}

	private void StartTradeStatusRefresh()
	{
		if (!_viewModel.ShouldMonitorTradeStatus || _tradeRefreshCancellation is not null)
			return;

		_tradeRefreshCancellation = new CancellationTokenSource();
		_ = RefreshTradeStatusPeriodicallyAsync(_tradeRefreshCancellation.Token);
	}

	private async Task RefreshTradeStatusPeriodicallyAsync(CancellationToken cancellationToken)
	{
		using var timer = new PeriodicTimer(TradeRefreshInterval);
		try
		{
			while (await timer.WaitForNextTickAsync(cancellationToken))
			{
				if (!_viewModel.ShouldMonitorTradeStatus)
					break;

				await _viewModel.RefreshTradeStatusAsync(cancellationToken);
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		finally
		{
			if (_tradeRefreshCancellation?.Token == cancellationToken)
			{
				_tradeRefreshCancellation.Dispose();
				_tradeRefreshCancellation = null;
			}
		}
	}

	private async void OnUncertainOutcomeCheckedClicked(object? sender, EventArgs e)
	{
		var confirmed = await DisplayAlertAsync(
			"Confirm backend check",
			"Only continue if you checked backend trade history and confirmed there is no matching order. Queue requests are not retried automatically.",
			"I confirmed",
			"Cancel");

		if (confirmed)
			_viewModel.ConfirmUncertainOutcomeChecked();
	}
}
