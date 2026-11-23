using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Boyka.Mobile.Models.Accounts;
using Boyka.Mobile.Models.Risk;
using Boyka.Mobile.Models.Signals;
using Boyka.Mobile.Models.Trades;

namespace Boyka.Mobile.Services.Api;

public sealed class BoykaApiClient : IBoykaApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    static BoykaApiClient()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    }

    private readonly HttpClient _httpClient;
    private readonly IBackendEndpointProvider _endpointProvider;

    public BoykaApiClient(HttpClient httpClient, IBackendEndpointProvider endpointProvider)
    {
        _httpClient = httpClient;
        _endpointProvider = endpointProvider;
    }

    public async Task<IReadOnlyList<TradingAccountDto>> GetAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), "api/accounts"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        var accounts = await response.Content.ReadFromJsonAsync<List<TradingAccountDto>>(
            JsonOptions,
            cancellationToken);

        return accounts
            ?? throw new InvalidDataException("The Boyka API returned an empty account response.");
    }

    public async Task<TradingAccountDto> GetAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), $"api/accounts/{accountId:D}"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TradingAccountDto>(
                   JsonOptions,
                   cancellationToken)
               ?? throw new InvalidDataException("The Boyka API returned an empty account detail response.");
    }

    public async Task<IReadOnlyList<TradeSignalDto>> GetSignalsAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), "api/signals"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        var signals = await response.Content.ReadFromJsonAsync<List<TradeSignalDto>>(
            JsonOptions,
            cancellationToken);

        return signals
            ?? throw new InvalidDataException("The Boyka API returned an empty signal response.");
    }

    public async Task<TradeSignalDto> GetSignalAsync(
        Guid signalId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), $"api/signals/{signalId:D}"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TradeSignalDto>(
                   JsonOptions,
                   cancellationToken)
               ?? throw new InvalidDataException("The Boyka API returned an empty signal detail response.");
    }

    public async Task<RiskProfileDto?> GetRiskProfileAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), $"api/risk/{accountId:D}"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<RiskProfileDto>(
            JsonOptions,
            cancellationToken)
            ?? throw new InvalidDataException("The Boyka API returned an empty risk profile response.");
    }

    public async Task<TradeOrderDto> QueueMt5TradeAsync(
        QueueMt5TradeRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            new Uri(_endpointProvider.GetBaseUri(), "api/trades/queue-mt5"),
            request,
            JsonOptions,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TradeOrderDto>(
            JsonOptions,
            cancellationToken)
            ?? throw new InvalidDataException("The queue endpoint returned an empty order response.");
    }

    public async Task<TradeOrderDto> GetTradeOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), $"api/trades/{orderId:D}"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<TradeOrderDto>(
            JsonOptions,
            cancellationToken)
            ?? throw new InvalidDataException("The trade detail endpoint returned an empty order response.");
    }

    public async Task<IReadOnlyList<TradeOrderDto>> GetTradeOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), "api/trades"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        var orders = await response.Content.ReadFromJsonAsync<List<TradeOrderDto>>(
            JsonOptions,
            cancellationToken);

        return orders
            ?? throw new InvalidDataException("The trade orders endpoint returned an empty response.");
    }

    public async Task<IReadOnlyList<TradeExecutionDto>> GetTradeExecutionsAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            new Uri(_endpointProvider.GetBaseUri(), $"api/trades/{orderId:D}/execution"),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        var executions = await response.Content.ReadFromJsonAsync<List<TradeExecutionDto>>(
            JsonOptions,
            cancellationToken);

        return executions
            ?? throw new InvalidDataException("The trade execution endpoint returned an empty response.");
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = GetErrorMessage(content, response.StatusCode);

        throw new BackendApiException(response.StatusCode, message);
    }

    private static string GetErrorMessage(string content, HttpStatusCode statusCode)
    {
        if (string.IsNullOrWhiteSpace(content))
            return $"The Boyka API returned HTTP {(int)statusCode}.";

        try
        {
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (document.RootElement.TryGetProperty("error", out var error)
                    && error.ValueKind == JsonValueKind.String)
                {
                    return error.GetString()!;
                }

                if (document.RootElement.TryGetProperty("title", out var title)
                    && title.ValueKind == JsonValueKind.String)
                {
                    return title.GetString()!;
                }
            }
        }
        catch (JsonException)
        {
            return $"The Boyka API returned HTTP {(int)statusCode}: {content}";
        }

        return $"The Boyka API returned HTTP {(int)statusCode}.";
    }
}
