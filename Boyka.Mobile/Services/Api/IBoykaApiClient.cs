using Boyka.Mobile.Models.Accounts;
using Boyka.Mobile.Models.Risk;
using Boyka.Mobile.Models.Signals;
using Boyka.Mobile.Models.Trades;

namespace Boyka.Mobile.Services.Api;

public interface IBoykaApiClient
{
    Task<IReadOnlyList<TradingAccountDto>> GetAccountsAsync(CancellationToken cancellationToken = default);
    Task<TradingAccountDto> GetAccountAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TradeSignalDto>> GetSignalsAsync(CancellationToken cancellationToken = default);
    Task<TradeSignalDto> GetSignalAsync(Guid signalId, CancellationToken cancellationToken = default);
    Task<RiskProfileDto?> GetRiskProfileAsync(Guid accountId, CancellationToken cancellationToken = default);
    Task<TradeOrderDto> QueueMt5TradeAsync(QueueMt5TradeRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TradeOrderDto>> GetTradeOrdersAsync(CancellationToken cancellationToken = default);
    Task<TradeOrderDto> GetTradeOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TradeExecutionDto>> GetTradeExecutionsAsync(Guid orderId, CancellationToken cancellationToken = default);
}
