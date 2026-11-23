namespace Boyka.Mobile;

public partial class MainPage : ContentPage
{
	private readonly ViewModels.Home.HomeViewModel _viewModel;

	public MainPage(ViewModels.Home.HomeViewModel viewModel)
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

	private async void OnAccountSelectionChanged(object? sender, EventArgs e)
	{
		if (_viewModel.IsLoading)
			return;

		await _viewModel.SelectAccountAsync(AccountPicker.SelectedItem as Models.Accounts.TradingAccountDto);
	}
}
