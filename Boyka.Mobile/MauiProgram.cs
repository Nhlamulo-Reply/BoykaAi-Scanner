using Boyka.Mobile.Services.Accounts;
using Boyka.Mobile.Services.Api;
using Boyka.Mobile.Services.Notifications;
using Boyka.Mobile.Services.Trades;
using Boyka.Mobile.ViewModels.Home;
using Boyka.Mobile.ViewModels.Profile;
using Boyka.Mobile.ViewModels.Signals;
using Boyka.Mobile.ViewModels.Trade;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Boyka.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<IBackendEndpointProvider, BackendEndpointProvider>();
		builder.Services.AddSingleton<ISignalUpdatesClient, SignalUpdatesClient>();
		builder.Services.AddSingleton<ISelectedAccountStore, SelectedAccountStore>();
		builder.Services.AddSingleton<ITradeReviewContext, TradeReviewContext>();
		builder.Services.AddSingleton<IInAppNotificationService, InAppNotificationService>();
		builder.Services.AddHttpClient<IBoykaApiClient, BoykaApiClient>(client =>
		{
			client.Timeout = TimeSpan.FromSeconds(10);
		});

		builder.Services.AddSingleton<AppShell>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<Views.SignalsPage>();
		builder.Services.AddTransient<Views.TradePage>();
		builder.Services.AddTransient<Views.AiDeskPage>();
		builder.Services.AddTransient<Views.ProfilePage>();
		builder.Services.AddTransient<HomeViewModel>();
		builder.Services.AddTransient<ProfileViewModel>();
		builder.Services.AddTransient<SignalsViewModel>();
		builder.Services.AddTransient<TradeCentreViewModel>();
		builder.Services.AddTransient<TradePageViewModel>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
