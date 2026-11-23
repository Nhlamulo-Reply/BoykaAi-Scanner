namespace Boyka.Mobile.Services.Api;

public sealed class BackendEndpointProvider : IBackendEndpointProvider
{
    private const string PreferenceKey = "backend_base_url";
    private string _baseUrl = Preferences.Default.Get(PreferenceKey, GetDevelopmentDefault());

    public string BaseUrl => _baseUrl;

    public bool IsConfigured => TryNormalize(_baseUrl, out _);

    public Uri GetBaseUri()
    {
        if (!TryNormalize(_baseUrl, out var normalized)
            || !Uri.TryCreate(normalized, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException("Set a valid Boyka API base URL before connecting.");
        }

        return baseUri;
    }

    public void SetBaseUrl(string baseUrl)
    {
        if (!TryNormalize(baseUrl, out var normalized))
        {
            throw new ArgumentException(
                "Enter an HTTP or HTTPS base URL without a path, query, or fragment.",
                nameof(baseUrl));
        }

        _baseUrl = normalized;
        Preferences.Default.Set(PreferenceKey, normalized);
    }

    private static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;

        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(uri.Host)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || uri.AbsolutePath != "/")
        {
            return false;
        }

        normalized = uri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
            ? uri.AbsoluteUri
            : $"{uri.AbsoluteUri}/";
        return true;
    }

    private static string GetDevelopmentDefault()
    {
#if DEBUG && ANDROID
        return "http://10.0.2.2:5047/";
#elif DEBUG && WINDOWS
        return "http://localhost:5047/";
#elif DEBUG
        return "http://localhost:5047/";
#else
        return string.Empty;
#endif
    }
}
