using Boyka.Mobile.Models.Signals;

namespace Boyka.Mobile.Services.Trades;

public interface ITradeReviewContext
{
    TradeSignalDto? SelectedSignal { get; set; }
    Guid? UncertainSignalId { get; set; }
}
