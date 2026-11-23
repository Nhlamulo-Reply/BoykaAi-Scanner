using Boyka.Mobile.Models.Signals;

namespace Boyka.Mobile.Services.Trades;

public sealed class TradeReviewContext : ITradeReviewContext
{
    private const string UncertainSignalPreferenceKey = "uncertain_trade_signal_id";

    public TradeSignalDto? SelectedSignal { get; set; }

    public Guid? UncertainSignalId
    {
        get
        {
            var value = Preferences.Default.Get(UncertainSignalPreferenceKey, string.Empty);
            return Guid.TryParse(value, out var id) ? id : null;
        }
        set
        {
            if (value is Guid id)
                Preferences.Default.Set(UncertainSignalPreferenceKey, id.ToString("D"));
            else
                Preferences.Default.Remove(UncertainSignalPreferenceKey);
        }
    }
}
