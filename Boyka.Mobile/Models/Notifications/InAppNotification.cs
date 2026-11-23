using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Boyka.Mobile.Models.Notifications;

public enum InAppNotificationDestination
{
    Signals,
    Trades
}

public sealed class InAppNotification : INotifyPropertyChanged
{
    private bool _isRead;

    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public bool IsRead
    {
        get => _isRead;
        set
        {
            if (_isRead == value)
                return;
            _isRead = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRead)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReadStateText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReadStateColor)));
        }
    }

    public InAppNotificationDestination Destination { get; set; }

    [JsonIgnore]
    public string ReadStateText => IsRead ? "READ" : "NEW";

    [JsonIgnore]
    public Color ReadStateColor => IsRead
        ? Color.FromArgb("#9AA9BA")
        : Color.FromArgb("#A3F56B");

    public event PropertyChangedEventHandler? PropertyChanged;
}
