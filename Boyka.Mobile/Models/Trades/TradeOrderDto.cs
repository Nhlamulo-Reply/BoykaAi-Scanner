using System.Text.Json.Serialization;
using System.Globalization;
using Boyka.Mobile.Models.Signals;

namespace Boyka.Mobile.Models.Trades;

public sealed class TradeOrderDto
{
    public Guid Id { get; set; }
    public Guid TradingAccountId { get; set; }
    public Guid? TradeSignalId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public SignalDirection Direction { get; set; }
    public decimal Volume { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }
    public TradeOrderStatus Status { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    [JsonIgnore]
    public string DisplayStatus => string.IsNullOrWhiteSpace(StatusName)
        ? Status.ToString()
        : StatusName;

    [JsonIgnore]
    public string DirectionLabel => Direction switch
    {
        SignalDirection.Buy => "BUY",
        SignalDirection.Sell => "SELL",
        _ => "UNKNOWN"
    };

    [JsonIgnore]
    public string ListStatusText => Status switch
    {
        TradeOrderStatus.Pending => "Pending",
        TradeOrderStatus.Accepted => "Accepted",
        TradeOrderStatus.Queued => "Queued for MT5 · not delivered",
        TradeOrderStatus.SentToMT5 => "Delivered · awaiting broker result",
        TradeOrderStatus.Executed => "Backend marked executed · verify acknowledgement",
        TradeOrderStatus.Rejected => "Rejected · open for details",
        TradeOrderStatus.Cancelled => "Cancelled",
        _ => "Status unknown"
    };

    [JsonIgnore]
    public string VolumeText => Volume.ToString("0.########", CultureInfo.CurrentCulture);

    [JsonIgnore]
    public string CreatedAtText => CreatedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    [JsonIgnore]
    public string ListSummaryText => $"{DirectionLabel} · {VolumeText} lot(s)";
}
