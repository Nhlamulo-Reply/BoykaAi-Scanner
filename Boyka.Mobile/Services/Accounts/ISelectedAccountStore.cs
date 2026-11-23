namespace Boyka.Mobile.Services.Accounts;

public interface ISelectedAccountStore
{
    Guid? SelectedAccountId { get; set; }
}
