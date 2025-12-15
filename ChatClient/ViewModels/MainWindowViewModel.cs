using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using ChatClient.Models;
using ChatClient.Services;
using ChatCore;
using System.Text;

namespace ChatClient.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private ObservableCollection<ContactViewModel> _contacts = new ();

    public ObservableCollection<ContactViewModel> Contacts
    {
        get => _contacts;
        set
        {
            _contacts = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<MessageViewModel> Messages { get; } = new ();

    private ContactViewModel? _selectedContact;

    public ContactViewModel? SelectedContact
    {
        get => _selectedContact;
        set
        {
            if (SetProperty(ref _selectedContact, value))
            {
                LoadMessagesForSelectedContact();
            }
        }
    }

    private string _newMessageText = string.Empty;

    public string NewMessageText
    {
        get => _newMessageText;
        set
        {
            if (SetProperty(ref _newMessageText, value))
            {
                (SendMessageCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public ICommand SendMessageCommand { get; }

    private readonly IAuthService _authService;
    private readonly IContactService _contactService;
    private readonly IMessageService _messageService;
    private readonly IMessageListenerService _messageListenerService;
    
    private string _authId = string.Empty;
    private Contact? _currentUser;

    // Local keypair for E2E
    private KeyPair _keyPair;

    public Contact? CurrentUser
    {
        get => _currentUser;
        set => SetProperty(ref _currentUser, value);
    }

    public MainWindowViewModel(IAuthService authService, IContactService contactService, IMessageService messageService, IMessageListenerService messageListenerService)
    {
        _authService = authService;
        _contactService = contactService;
        _messageService = messageService;
        _messageListenerService = messageListenerService;
        
        _ = InitialConnect();
        
        SendMessageCommand = new RelayCommand(
            _ => SendMessage(),
            _ => !string.IsNullOrWhiteSpace(NewMessageText) && SelectedContact != null
        );

        _messageListenerService.OnMessageReceived += HandleIncomingMessage;
        _messageListenerService.OnUsersUpdated += UpdateUserList;

        _messageListenerService.StartListening();
    }

    private async Task InitialConnect()
    {
        _keyPair = new Cryptography().GenerateKeyPair();
        _authId = await _authService.InitializeAndConnectAsync(_keyPair);
    }
    
    private void LoadMessagesForSelectedContact()
    {
        Messages.Clear();

        if (SelectedContact != null)
        {
            foreach (var message in _messageService.GetMessagesForContact(SelectedContact.Id))
            {
                Messages.Add(new MessageViewModel(message.FromId, message.ToId, message.Ciphertext, message.Timestamp, _authId));
            }
        }
    }

    private void AddMessage(string messageId, string chatId, string fromId, string targetId, string content, DateTime timestamp)
    {
        _messageService.AddMessage(chatId, new Message
        {
            MessageId = messageId,
            TimeString = timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
            Ciphertext = content,
            FromId = fromId,
            ToId = targetId
        });
        Messages.Add(new MessageViewModel(fromId, targetId, content, timestamp, _authId));
    }

    private async void SendMessage()
    {
        if (SelectedContact == null || string.IsNullOrWhiteSpace(NewMessageText))
            return;

        string messageId = Guid.NewGuid().ToString();
        string targetId = SelectedContact.Id;

        if (targetId != _authId)
            await _messageService.SendMessageAsync(messageId, targetId, NewMessageText, SelectedContact.PublicKey);
        AddMessage(messageId, targetId, _authId, targetId, NewMessageText, DateTime.Now);

        NewMessageText = string.Empty;
    }

    private void HandleIncomingMessage(Message message)
    {
        try
        {
            string plaintext;

            try
            {
                var pkg = Cryptography.DeserializePackage(message.Ciphertext);
                var crypt = new Cryptography();

                var plainBytes = crypt.Decrypt(pkg, _keyPair.PrivateKeyPem);
                plaintext = Encoding.UTF8.GetString(plainBytes);
            }
            catch (Exception ex)
            {
                plaintext = message.Ciphertext;
            }

            AddMessage(message.MessageId, message.FromId, message.FromId, message.ToId, plaintext, message.Timestamp);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling incoming message: {ex.Message}");
            AddMessage(message.MessageId, message.FromId, message.FromId, message.ToId, message.Ciphertext, message.Timestamp);
        }

        if (_selectedContact != null)
        {
            _selectedContact.SetLastMessage(message);
        }
    }

    private void UpdateUserList(List<Contact> users)
    {
        _contacts.Clear();
        foreach (var user in users)
        {
            if (user.Id == _authId)
            {
                CurrentUser = user;
                continue;
            }
            _contactService.AddContact(user);
            var lastMessage = _messageService.GetMessagesForContact(user.Id).LastOrDefault();
            _contacts.Add(new ContactViewModel(user, lastMessage));
        }
    }
}

