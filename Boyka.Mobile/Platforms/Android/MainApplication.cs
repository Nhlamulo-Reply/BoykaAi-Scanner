using Android.App;
using Android.Runtime;

namespace Boyka.Mobile;

#if DEBUG
[Application(
	UsesCleartextTraffic = true,
	NetworkSecurityConfig = "@xml/network_security_config")]
#else
[Application]
#endif
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
