using System.Collections.ObjectModel;
using System.Net;
using System.Text.Json;
using Boyka.Mobile.Models.Accounts;
using Boyka.Mobile.Services.Accounts;
using Boyka.Mobile.Services.Api;
using Boyka.Mobile.ViewModels.Base;

namespace Boyka.Mobile.ViewModels.Home;

public sealed class HomeViewModel : ObservableObject
{
    private readonly IBoykaApiClient _apiClient;
    private readonly IBackendEndpointProvider _endpointProvider;
    private readonly ISelectedAccountStore _selectedAccountStore;
    private bool _isLoading;
    private TradingAccountDto? _selectedAccount;
    private TradingAccountDto? _accountDetails;
    private string _apiStatusText = "API · Not checked";
    private Color _apiStatusColor = Color.FromArgb("#55D6E8");
    private string _statusMessage = "Refresh to check the API and load accounts.";
    private string _errorMessage = string.Empty;
    private string _lastUpdatedText = "Not checked yet";

    public ObservableCollection<TradingAccountDto> Accounts { get; } = [];

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnPropertyChanged(nameof(RefreshButtonText));
                OnPropertyChanged(nameof(CanRefresh));
            }
        }
    }

    public string RefreshButtonText => IsLoading ? "Refreshing…" : "Refresh";
    public bool CanRefresh => !IsLoading;

    public TradingAccountDto? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (!SetProperty(ref _selectedAccount, value))
                return;

            OnPropertyChanged(nameof(HasAccountSelection));
            OnPropertyChanged(nameof(HasNoAccountSelection));
            OnPropertyChanged(nameof(SelectedAccountName));
            OnPropertyChanged(nameof(AccountModeText));
        }
    }

    public TradingAccountDto? AccountDetails
    {
        get => _accountDetails;
        private set
        {
            if (SetProperty(ref _accountDetails, value))
            {
                OnPropertyChanged(nameof(HasAccountDetails));
                OnPropertyChanged(nameof(AccountModeText));
                OnPropertyChanged(nameof(AccountStatusText));
            }
        }
    }

    public bool HasAccountSelection => SelectedAccount is not null;
    public bool HasNoAccountSelection => SelectedAccount is null;
    public bool HasAccountDetails => AccountDetails is not null;

    public string SelectedAccountName =>
        AccountDetails?.AccountName ?? SelectedAccount?.AccountName ?? "No account selected";

    public string AccountModeText => SelectedAccount is null
        ? string.Empty
        : SelectedAccount.IsDemo ? "DEMO" : "LIVE";

    public string AccountStatusText => AccountDetails is null
        ? string.Empty
        : AccountDetails.IsActive ? "ACTIVE" : "INACTIVE";

    public string ApiStatusText
    {
        get => _apiStatusText;
        private set => SetProperty(ref _apiStatusText, value);
    }

    public Color ApiStatusColor
    {
        get => _apiStatusColor;
        private set => SetProperty(ref _apiStatusColor, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string LastUpdatedText
    {
        get => _lastUpdatedText;
        private set => SetProperty(ref _lastUpdatedText, value);
    }

    public HomeViewModel(
        IBoykaApiClient apiClient,
        IBackendEndpointProvider endpointProvider,
        ISelectedAccountStore selectedAccountStore)
    {
        _apiClient = apiClient;
        _endpointProvider = endpointProvider;
        _selectedAccountStore = selectedAccountStore;

        if (!_endpointProvider.IsConfigured)
        {
            ApiStatusText = "API · Not configured";
            ApiStatusColor = Color.FromArgb("#F5B95F");
            StatusMessage = "Set the API base URL in Profile before loading accounts.";
        }
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoading)
            return;

        ErrorMessage = string.Empty;

        if (!_endpointProvider.IsConfigured)
        {
            ApiStatusText = "API · Not configured";
            ApiStatusColor = Color.FromArgb("#F5B95F");
            StatusMessage = "Set the API base URL in Profile before loading accounts.";
            return;
        }

        IsLoading = true;
        ApiStatusText = "API · Checking";
        ApiStatusColor = Color.FromArgb("#55D6E8");
        StatusMessage = "Contacting the Boyka API…";

        try
        {
            var accounts = await _apiClient.GetAccountsAsync(cancellationToken);
            Accounts.Clear();
            foreach (var account in accounts)
                Accounts.Add(account);

            ApiStatusText = "API · Reachable";
            ApiStatusColor = Color.FromArgb("#35C98A");
            StatusMessage = accounts.Count == 0
                ? "API reachable. No trading accounts are available."
                : $"API reachable. {accounts.Count} account(s) available.";
            LastUpdatedText = $"Updated {DateTime.Now:t}";

            var savedId = _selectedAccountStore.SelectedAccountId;
            var selected = savedId is Guid id
                ? Accounts.FirstOrDefault(account => account.Id == id)
                : null;

            SelectedAccount = selected;
            if (selected is null)
            {
                AccountDetails = null;
                _selectedAccountStore.SelectedAccountId = null;
                if (savedId is not null)
                    StatusMessage += " The previously selected account is no longer available.";
            }
            else
            {
                await LoadAccountDetailsAsync(selected.Id, cancellationToken);
            }
        }
        catch (BackendApiException ex)
        {
            SetApiFailure(ex);
        }
        catch (HttpRequestException)
        {
            SetNetworkFailure("Could not reach the API. Check the URL, that the backend is running, and that this device can reach the host.");
        }
        catch (TaskCanceledException)
        {
            SetNetworkFailure("The API request timed out. Check the connection and try again.");
        }
        catch (JsonException)
        {
            SetApiFailure("The API response could not be read. Check that the configured URL points to the Boyka API.");
        }
        catch (InvalidDataException ex)
        {
            SetApiFailure(ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task SelectAccountAsync(
        TradingAccountDto? account,
        CancellationToken cancellationToken = default)
    {
        SelectedAccount = account;
        _selectedAccountStore.SelectedAccountId = account?.Id;
        AccountDetails = null;
        ErrorMessage = string.Empty;

        if (account is null || !_endpointProvider.IsConfigured)
            return;

        await LoadAccountDetailsAsync(account.Id, cancellationToken);
    }

    private async Task LoadAccountDetailsAsync(Guid accountId, CancellationToken cancellationToken)
    {
        try
        {
            AccountDetails = await _apiClient.GetAccountAsync(accountId, cancellationToken);
        }
        catch (BackendApiException ex)
        {
            SetApiFailure(ex);
        }
        catch (HttpRequestException)
        {
            SetNetworkFailure("Could not load the selected account details.");
        }
        catch (TaskCanceledException)
        {
            SetNetworkFailure("Loading account details timed out.");
        }
        catch (JsonException)
        {
            SetApiFailure("The account detail response could not be read.");
        }
        catch (InvalidDataException ex)
        {
            SetApiFailure(ex.Message);
        }
    }

    private void SetApiFailure(BackendApiException exception)
    {
        var status = exception.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "API · Authentication required",
            HttpStatusCode.Forbidden => "API · Access denied",
            HttpStatusCode.NotFound => "API · Resource not found",
            _ => $"API · Error {(int)exception.StatusCode}"
        };

        SetApiFailure(status, exception.Message);
    }

    private void SetApiFailure(string message)
    {
        SetApiFailure("API · Error", message);
    }

    private void SetApiFailure(string status, string message)
    {
        ApiStatusText = status;
        ApiStatusColor = Color.FromArgb("#FF626E");
        StatusMessage = "The API request did not complete successfully.";
        ErrorMessage = message;
    }

    private void SetNetworkFailure(string message)
    {
        ApiStatusText = "API · Unavailable";
        ApiStatusColor = Color.FromArgb("#FF626E");
        StatusMessage = "The backend could not be reached.";
        ErrorMessage = message;
    }
}
