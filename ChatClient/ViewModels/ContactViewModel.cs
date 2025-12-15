using ChatClient.Models;

namespace ChatClient.ViewModels;

public class ContactViewModel
{
    private readonly Contact _contact;
    private Message? _lastMessage;

    public ContactViewModel(Contact contact, Message? lastMessage = null)
    {
        _contact = contact;
        _lastMessage = lastMessage;
    }

    public void SetLastMessage(Message msg)
    {
        _lastMessage = msg;
    }

    public string Id => _contact.Id;
    public string Name
    {
        get => _contact.Name;
        set => _contact.Name = value;
    }
    public string LastMessage
    {
        get => _lastMessage?.Text ?? string.Empty;
    }

    public string TimeString => _lastMessage?.Timestamp.ToString("HH:mm:ss") ?? string.Empty;

    public string PublicKey => _contact.PublicKey;

    public Contact Contact => _contact;
}
