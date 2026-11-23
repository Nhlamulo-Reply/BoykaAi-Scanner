using Boyka.Mobile.Models.Signals;

namespace Boyka.Mobile.Models.Trades;

public sealed class QueueMt5TradeRequest
{
    public Guid TradingAccountId { get; set; }
    public Guid? TradeSignalId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public int Direction { get; set; }
    public decimal Volume { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal StopLoss { get; set; }
    public decimal TakeProfit { get; set; }

    public static QueueMt5TradeRequest From(
        Guid accountId,
        TradeSignalDto signal,
        decimal volume,
        decimal entryPrice,
        decimal stopLoss,
        decimal takeProfit) => new()
    {
        TradingAccountId = accountId,
        TradeSignalId = signal.Id,
        Symbol = signal.Symbol,
        Direction = (int)signal.Direction,
        Volume = volume,
        EntryPrice = entryPrice,
        StopLoss = stopLoss,
        TakeProfit = takeProfit
    };
}
