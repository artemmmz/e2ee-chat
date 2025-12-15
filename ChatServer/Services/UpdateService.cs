using System.Collections.Generic;
using System.Linq;
using ChatServer.Interfaces;
using ChatServer.Models;

namespace ChatServer.Services;

public class UpdateService : IUpdateService
{
    private readonly IClientRepository _clientRepository;
    private readonly Dictionary<string, List<Update>> _updates = new();
    private readonly object _lock = new();

    public UpdateService(IClientRepository clientRepository)
    {
        _clientRepository = clientRepository;
    }

    public void BroadcastContacts()
    {
        var clients = _clientRepository.GetAll();
        var message = clients.Select(c => new
        {
            id = c.Id,
            name = c.Name,
            publicKey = c.PublicKey
        }).ToList();

        foreach (var client in clients)
        {
            AddUpdate(client.Id, new Update(UpdateType.UpdateContacts, message));
        }
    }

    public void AddUpdate(string clientId, Update update)
    {
        lock (_lock)
        {
            if (!_updates.ContainsKey(clientId))
            {
                _updates[clientId] = new List<Update>();
            }
            _updates[clientId].Add(update);
        }
    }

    public List<Update> GetUpdates(string clientId)
    {
        lock (_lock)
        {
            if (_updates.ContainsKey(clientId))
            {
                var clientUpdates = _updates[clientId];
                _updates[clientId] = new List<Update>();
                return clientUpdates;
            }
            return new List<Update>();
        }
    }

    public void RemoveUpdatesForClient(string clientId)
    {
        lock (_lock)
        {
            if (_updates.ContainsKey(clientId))
            {
                _updates.Remove(clientId);
            }
        }
    }
}

