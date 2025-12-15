using System.Text.Json;
using System.Linq;
using System;
using ChatServer.Interfaces;
using ChatServer.Models;
using ChatCore;
using System.Security.Cryptography;

namespace ChatServer.Handlers;
public class RequestHandler : IRequestHandler
{
    private readonly IClientRepository _clientRepository;
    private readonly IUpdateService _updateService;

    public RequestHandler(IClientRepository clientRepository, IUpdateService updateService)
    {
        _clientRepository = clientRepository;
        _updateService = updateService;
    }

    public string ProcessRequest(string json, Client client)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var method = doc.RootElement.GetProperty("method").GetString();
            Console.WriteLine($"Call method {method} by client {client.Id}");
            return method switch
            {
                "connect" => HandleConnect(doc, client),
                "getUsers" => HandleGetUsers(),
                "setName" => HandleSetName(doc, client),
                "message" => HandleMessage(doc, client),
                "getUpdates" => HandleGetUpdates(client),
                _ => "{\"error\":\"Unknown method\"}"
            };
        }
        catch
        {
            return "{\"error\":\"Invalid JSON\"}";
        }
    }

    private string HandleConnect(JsonDocument doc, Client client)
    {
        try
        {
            var publicKeyString = doc.RootElement.GetProperty("publicKey").GetString();
            if (string.IsNullOrEmpty(publicKeyString))
            {
                return "{\"error\":\"Missing publicKey\"}";
            }

            try
            {
                var publicKey = Convert.FromBase64String(publicKeyString);
                client.PublicKey = publicKey;
            }
            catch (FormatException)
            {
                return "{\"error\":\"Invalid Base64 publicKey\"}";
            }

            _updateService.BroadcastContacts();
            return JsonSerializer.Serialize(new { status = "connected", id = client.Id });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in HandleConnect: {ex.Message}");
            return "{\"error\":\"Internal server error\"}";
        }
    }

    private string HandleGetUsers()
    {
        var users = _clientRepository.GetAll().Select(c => new
        {
            id = c.Id,
            name = c.Name,
            hasKey = c.PublicKey != null
        }).ToList();

        return JsonSerializer.Serialize(new { method = "users", users });
    }

    private string HandleSetName(JsonDocument doc, Client client)
    {
        var newName = doc.RootElement.GetProperty("name").GetString();
        client.Name = newName ?? "Аноним";
        return "{\"status\":\"name_changed\"}";
    }

    private string HandleP2PKey(JsonDocument doc, Client client)
    {
        var targetId = doc.RootElement.GetProperty("targetId").GetString();
        var publicKey = doc.RootElement.GetProperty("publicKey").GetString();

        var target = _clientRepository.FindById(targetId!);
        if (target != null)
        {
            var payload = JsonSerializer.Serialize(new
            {
                method = "p2pKey",
                fromId = client.Id,
                publicKey
            });
            _updateService.AddUpdate(target.Id, new Update(UpdateType.Message, payload));
        }

        return "{\"status\":\"key_sent\"}";
    }

    private string HandleMessage(JsonDocument doc, Client client)
    {
        try
        {
            var messageId = doc.RootElement.GetProperty("messageId").GetString();
            var targetId = doc.RootElement.GetProperty("targetId").GetString();

            var packageElement = doc.RootElement.GetProperty("package");
            var packageJson = packageElement;

            var target = _clientRepository.FindById(targetId!);
            if (target != null)
            {
                var message = JsonSerializer.Serialize(new
                {
                    messageId,
                    fromId = client.Id,
                    fromName = client.Name,
                    package = packageJson
                });
                _updateService.AddUpdate(target.Id, new Update(UpdateType.Message, message));
            }

            return "{\"status\":\"sent\"}";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in HandleMessage: {ex.Message}");
            return "{\"error\":\"Internal server error\"}";
        }
    }

    private string HandleGetUpdates(Client client)
    {
        var updates = _updateService.GetUpdates(client.Id);
        _updateService.RemoveUpdatesForClient(client.Id);
        return JsonSerializer.Serialize(new { method = "updates", updates });
    }
}
