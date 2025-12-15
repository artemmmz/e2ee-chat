using System;
using System.Collections.Generic;
using System.Linq;
using ChatClient.Models;
using ChatClient.Repositories;
using System.Threading.Tasks;
using ChatCore;
using System.Text;

namespace ChatClient.Services;

public interface IMessageService
{
    Task SendMessageAsync(string messageId, string targetId, string content, string recipientPublicKeyPem);
    IEnumerable<Message> GetMessagesForContact(string contactId);
    void AddMessage(string chatId, Message message);
}

public class MessageService : IMessageService
{
    private readonly Dictionary<string, List<Message>> _messagesByContactId = new Dictionary<string, List<Message>>();
    private readonly Dictionary<string, Message> _messagesByMessageId = new Dictionary<string, Message>();
    private readonly IMessageRepository _messageRepository;

    public MessageService(IMessageRepository messageRepository)
    {
        _messageRepository = messageRepository;
    }

    public IEnumerable<Message> GetMessagesForContact(string contactId)
    {
        return _messagesByContactId.TryGetValue(contactId, out var messages) ? messages : Enumerable.Empty<Message>();
    }

    public void AddMessage(string contactId, Message message)
    {
        if (_messagesByMessageId.ContainsKey(message.MessageId))
            return;
        if (!_messagesByContactId.ContainsKey(contactId))
        {
            _messagesByContactId[contactId] = new List<Message>();
        }
        _messagesByContactId[contactId].Add(message);
        _messagesByMessageId[message.MessageId] = message;
    }

    public async Task SendMessageAsync(string messageId, string targetId, string content, string recipientPublicKeyPem)
    {
        var cryptography = new Cryptography();
        if (!recipientPublicKeyPem.StartsWith("-----BEGIN PUBLIC KEY-----"))
        {
            recipientPublicKeyPem = $"-----BEGIN PUBLIC KEY-----\n{recipientPublicKeyPem}\n-----END PUBLIC KEY-----";
        }

        var encryptedPackage = cryptography.Encrypt(
            Encoding.UTF8.GetBytes(content),
            recipientPublicKeyPem
        );

        string encryptedContent = Cryptography.SerializePackage(encryptedPackage);

        Console.WriteLine("Serialized Package JSON:");
        Console.WriteLine(encryptedContent);

        await _messageRepository.SendMessageAsync(messageId, targetId, encryptedContent);
    }
}
