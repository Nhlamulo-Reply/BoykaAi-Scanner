namespace Boyka.Mobile.Controls;

public partial class MetricCard : ContentView
{
	public static readonly BindableProperty TitleProperty =
		BindableProperty.Create(nameof(Title), typeof(string), typeof(MetricCard), string.Empty);

	public static readonly BindableProperty ValueProperty =
		BindableProperty.Create(nameof(Value), typeof(string), typeof(MetricCard), string.Empty);

	public static readonly BindableProperty CaptionProperty =
		BindableProperty.Create(nameof(Caption), typeof(string), typeof(MetricCard), string.Empty);

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public string Value
	{
		get => (string)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	public string Caption
	{
		get => (string)GetValue(CaptionProperty);
		set => SetValue(CaptionProperty, value);
	}

	public MetricCard()
	{
		InitializeComponent();
	}
}
