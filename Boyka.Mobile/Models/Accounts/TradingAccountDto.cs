using System.Text.Json.Serialization;

namespace Boyka.Mobile.Models.Accounts;

public sealed class TradingAccountDto
{
    public Guid Id { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public string BrokerName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string ServerName { get; set; } = string.Empty;
    public string AccountCurrency { get; set; } = string.Empty;
    public bool IsDemo { get; set; }
    public string ExecutionMode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonIgnore]
    public string DisplayName => $"{AccountName} · {(IsDemo ? "DEMO" : "LIVE")}";

    [JsonIgnore]
    public string AccountNumberMasked =>
        string.IsNullOrWhiteSpace(AccountNumber)
            ? "Not available"
            : AccountNumber.Length <= 4
                ? $"****{AccountNumber}"
                : $"****{AccountNumber[^4..]}";
}
