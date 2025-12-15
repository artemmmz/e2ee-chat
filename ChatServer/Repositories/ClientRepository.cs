using System.Collections.Generic;
using System.Linq;
using ChatServer.Models;
using ChatServer.Interfaces;

namespace ChatServer.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly List<Client> _clients = new();
    private readonly object _lock = new();

    public void Add(Client client)
    {
        lock (_lock)
        {
            _clients.Add(client);
        }
    }

    public void Remove(Client client)
    {
        lock (_lock)
        {
            _clients.Remove(client);
        }
    }

    public Client? FindById(string id)
    {
        lock (_lock)
        {
            return _clients.FirstOrDefault(c => c.Id == id);
        }
    }

    public List<Client> GetAll()
    {
        lock (_lock)
        {
            return _clients.ToList();
        }
    }
}

