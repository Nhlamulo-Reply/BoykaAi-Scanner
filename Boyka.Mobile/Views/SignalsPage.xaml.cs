using Boyka.Mobile.Models.Signals;
using Boyka.Mobile.ViewModels.Signals;

namespace Boyka.Mobile.Views;

public partial class SignalsPage : ContentPage
{
	private readonly SignalsViewModel _viewModel;

	public SignalsPage(SignalsViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.LoadAsync();
	}

	private async void OnRefreshClicked(object? sender, EventArgs e)
	{
		await _viewModel.LoadAsync();
	}

	private async void OnSignalTapped(object? sender, TappedEventArgs e)
	{
		if (sender is BindableObject { BindingContext: TradeSignalDto signal })
			await _viewModel.SelectSignalAsync(signal);
	}

	private void OnBackToFeedClicked(object? sender, EventArgs e)
	{
		_viewModel.ClearSelectedSignal();
	}

	private async void OnReviewTradeClicked(object? sender, EventArgs e)
	{
		if (_viewModel.PrepareTradeReview())
			await Shell.Current.GoToAsync("//trade");
	}
}
