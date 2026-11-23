using Microsoft.Extensions.DependencyInjection;

namespace Boyka.Mobile;

public partial class AppShell : Shell
{
	public AppShell(IServiceProvider services)
	{
		InitializeComponent();
		HomeShellContent.Content = services.GetRequiredService<MainPage>();
		SignalsShellContent.Content = services.GetRequiredService<Views.SignalsPage>();
		TradeShellContent.Content = services.GetRequiredService<Views.TradePage>();
		AiDeskShellContent.Content = services.GetRequiredService<Views.AiDeskPage>();
		ProfileShellContent.Content = services.GetRequiredService<Views.ProfilePage>();
	}
}
