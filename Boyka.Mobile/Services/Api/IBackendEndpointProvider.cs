namespace Boyka.Mobile.Services.Api;

public interface IBackendEndpointProvider
{
    string BaseUrl { get; }
    bool IsConfigured { get; }
    Uri GetBaseUri();
    void SetBaseUrl(string baseUrl);
}
