namespace Boyka.Mobile.Models.Trades;

public sealed class TradeTimelineStep
{
    public string Title { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public string TimeText { get; init; } = string.Empty;
    public bool IsConfirmed { get; init; }
    public bool IsWarning { get; init; }

    public string StatusText => IsConfirmed ? "REPORTED" : IsWarning ? "WARNING" : "NOT REPORTED";

    public Color StatusColor => IsWarning
        ? Color.FromArgb("#F5B95F")
        : IsConfirmed
            ? Color.FromArgb("#35C98A")
            : Color.FromArgb("#9AA9BA");
}
