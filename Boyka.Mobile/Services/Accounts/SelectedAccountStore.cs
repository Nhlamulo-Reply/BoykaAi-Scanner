namespace Boyka.Mobile.Services.Accounts;

public sealed class SelectedAccountStore : ISelectedAccountStore
{
    private const string PreferenceKey = "selected_trading_account_id";

    public Guid? SelectedAccountId
    {
        get
        {
            var value = Preferences.Default.Get(PreferenceKey, string.Empty);
            return Guid.TryParse(value, out var id) ? id : null;
        }
        set
        {
            if (value is Guid id)
                Preferences.Default.Set(PreferenceKey, id.ToString("D"));
            else
                Preferences.Default.Remove(PreferenceKey);
        }
    }
}
