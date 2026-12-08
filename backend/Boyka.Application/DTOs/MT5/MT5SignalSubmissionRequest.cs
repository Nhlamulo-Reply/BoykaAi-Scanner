using System.ComponentModel.DataAnnotations;

namespace Boyka.Application.DTOs.MT5;

/// <summary>Authenticated, EA-originated strategy signal receipt contract.</summary>
public sealed class MT5SignalSubmissionRequest
{
    [Required, MaxLength(200)] public string SignalId { get; set; } = string.Empty;
    [Required, MaxLength(50)] public string Source { get; set; } = string.Empty;
    [Required, MaxLength(50)] public string Strategy { get; set; } = string.Empty;
    [Required, MaxLength(50)] public string StrategyVersion { get; set; } = string.Empty;
    [Required, MaxLength(50)] public string EaVersion { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string BrokerSymbol { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Timeframe { get; set; } = string.Empty;
    [Required, RegularExpression("^(BUY|SELL)$")] public string Direction { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string SetupType { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string ZoneType { get; set; } = string.Empty;
    [Range(0.00000001, double.MaxValue)] public decimal EntryPrice { get; set; }
    [Range(0.00000001, double.MaxValue)] public decimal StopLoss { get; set; }
    [Range(0.00000001, double.MaxValue)] public decimal TakeProfit1 { get; set; }
    [Range(0.00000001, double.MaxValue)] public decimal TakeProfit2 { get; set; }
    [Range(0.00000001, double.MaxValue)] public decimal TakeProfit3 { get; set; }
    [Range(0.00000001, 5)] public decimal RiskReward { get; set; }
    [Range(0, 100)] public decimal? SignalStrength { get; set; }
    public DateTime BarTimeUtc { get; set; }
    public DateTime GeneratedAtUtc { get; set; }
}
