using System;
using System.Text.Json;
using System.Threading.Tasks;
using ChatClient.Models;
using System.Collections.Generic;
using Avalonia.Threading;
using ChatClient.Repositories;

namespace ChatClient.Services;

public interface IMessageListenerService
{
    event Action<ChatClient.Models.Message> OnMessageReceived;
    event Action<List<ChatClient.Models.Contact>> OnUsersUpdated;
    void StartListening();
}

public class MessageListenerService : IMessageListenerService
{
    private readonly IUpdateRepository _updateRepository;

    public event Action<Message>? OnMessageReceived;
    public event Action<List<Contact>> OnUsersUpdated = _ => { }; 

    public MessageListenerService(IUpdateRepository updateRepository)
    {
        _updateRepository = updateRepository;
    }

    public void StartListening()
    {
        Task.Run(async () => await ListenForUpdates());
    }

    private async Task ListenForUpdates()
    {
        while (true)
        {
            try
            {
                var updates = await _updateRepository.GetUpdatesAsync();

                foreach (var update in updates)
                {
                    await ProcessUpdate(update);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in StartListening: {ex.Message}");
            }

            await Task.Delay(3000);
        }
    }

    private async Task ProcessUpdate(Update update)
    {
        if (update.Type == UpdateType.Message)
        {
            await HandleMessageUpdate(update);
        }
        else if (update.Type == UpdateType.UpdateContacts)
        {
            await HandleContactsUpdate(update);
        }
    }

    private async Task HandleMessageUpdate(Update update)
    {
        try
        {
            if (update.Message.ValueKind == JsonValueKind.Undefined)
            {
                Console.WriteLine("Update message is undefined.");
                return;
            }

            var rawMessage = update.Message.GetString();

            var json = JsonDocument.Parse(rawMessage);
            var messageId = json.RootElement.GetProperty("messageId").GetString();
            var fromId = json.RootElement.GetProperty("fromId").GetString();
            var ciphertext = json.RootElement.GetProperty("package").ToString();
            var timestamp = DateTime.Now;

            var message = new Message
            {
                MessageId = messageId ?? string.Empty,
                FromId = fromId ?? string.Empty,
                Ciphertext = ciphertext,
                Timestamp = timestamp
            };

            await Dispatcher.UIThread.InvokeAsync(() => OnMessageReceived?.Invoke(message));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing message update: {ex.Message}");
        }
    }

    private async Task HandleContactsUpdate(Update update)
    {
        try
        {
            if (update.Message.ValueKind == JsonValueKind.Undefined)
            {
                Console.WriteLine("Update message is undefined.");
                return;
            }

            var json = update.Message.GetRawText();
            if (string.IsNullOrWhiteSpace(json))
            {
                Console.WriteLine("Update message is null or empty.");
                return;
            }
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var users = JsonSerializer.Deserialize<List<Contact>>(json, options);
            if (users != null)
            {
                await Dispatcher.UIThread.InvokeAsync(() => OnUsersUpdated.Invoke(users));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing contacts update: {ex.Message}");
        }
    }
}
