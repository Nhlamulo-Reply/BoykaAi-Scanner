namespace Boyka.Mobile.Models.Trades;

public sealed class TradeExecutionDto
{
    public Guid Id { get; set; }
    public Guid TradeOrderId { get; set; }
    public long? Mt5TicketNumber { get; set; }
    public decimal ExecutionPrice { get; set; }
    public decimal ExecutedVolume { get; set; }
    public TradeExecutionStatus ExecutionStatus { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime ExecutedAt { get; set; }
}
