using System.Globalization;
using System.Text.Json.Serialization;

namespace Boyka.Mobile.Models.Signals;

public sealed class TradeSignalDto
{
    public Guid Id { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public SignalDirection Direction { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }
    public SignalStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonIgnore]
    public string DirectionLabel => Direction switch
    {
        SignalDirection.Buy => "BUY",
        SignalDirection.Sell => "SELL",
        _ => "UNKNOWN"
    };

    [JsonIgnore]
    public string StatusLabel => Status switch
    {
        SignalStatus.Pending => "PENDING",
        SignalStatus.Active => "ACTIVE",
        SignalStatus.Closed => "CLOSED",
        SignalStatus.Cancelled => "CANCELLED",
        _ => "UNKNOWN"
    };

    [JsonIgnore]
    public Color DirectionColor => Direction switch
    {
        SignalDirection.Buy => Color.FromArgb("#35C98A"),
        SignalDirection.Sell => Color.FromArgb("#F07878"),
        _ => Color.FromArgb("#9AA9BA")
    };

    [JsonIgnore]
    public Color StatusColor => Status switch
    {
        SignalStatus.Active => Color.FromArgb("#35C98A"),
        SignalStatus.Pending => Color.FromArgb("#F5B95F"),
        SignalStatus.Closed => Color.FromArgb("#9AA9BA"),
        SignalStatus.Cancelled => Color.FromArgb("#FF626E"),
        _ => Color.FromArgb("#9AA9BA")
    };

    [JsonIgnore]
    public string EntryPriceText => EntryPrice.ToString("0.########", CultureInfo.CurrentCulture);

    [JsonIgnore]
    public string StopLossText => StopLoss.ToString("0.########", CultureInfo.CurrentCulture);

    [JsonIgnore]
    public string TakeProfitText => TakeProfit.ToString("0.########", CultureInfo.CurrentCulture);
}
