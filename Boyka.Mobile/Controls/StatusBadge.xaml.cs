namespace Boyka.Mobile.Controls;

public partial class StatusBadge : ContentView
{
	public static readonly BindableProperty TextProperty =
		BindableProperty.Create(nameof(Text), typeof(string), typeof(StatusBadge), string.Empty);

	public static readonly BindableProperty AccentColorProperty =
		BindableProperty.Create(nameof(AccentColor), typeof(Color), typeof(StatusBadge), Colors.White);

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public Color AccentColor
	{
		get => (Color)GetValue(AccentColorProperty);
		set => SetValue(AccentColorProperty, value);
	}

	public StatusBadge()
	{
		InitializeComponent();
	}
}
