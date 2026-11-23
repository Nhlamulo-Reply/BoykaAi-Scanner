using Boyka.Mobile.Models.Notifications;

namespace Boyka.Mobile.Views;

public partial class ProfilePage : ContentPage
{
	private readonly ViewModels.Profile.ProfileViewModel _viewModel;

	public ProfilePage(ViewModels.Profile.ProfileViewModel viewModel)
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

	private async void OnTestConnectionClicked(object? sender, EventArgs e)
	{
		await _viewModel.SaveAndTestAsync();
	}

	private async void OnCheckNotificationsClicked(object? sender, EventArgs e)
	{
		await _viewModel.CheckForNotificationUpdatesAsync();
	}

	private void OnMarkAllNotificationsReadClicked(object? sender, EventArgs e)
	{
		_viewModel.MarkAllNotificationsRead();
	}

	private async void OnNotificationTapped(object? sender, TappedEventArgs e)
	{
		if (sender is not BindableObject { BindingContext: InAppNotification notification })
			return;

		var destination = _viewModel.MarkNotificationRead(notification.Id);
		var route = destination switch
		{
			InAppNotificationDestination.Signals => "//signals",
			InAppNotificationDestination.Trades => "//trade",
			_ => null
		};

		if (route is not null)
			await Shell.Current.GoToAsync(route);
	}
}
