using System.Collections.Generic;
using ChatServer.Models;

namespace ChatServer.Interfaces;
public interface IClientRepository
{
    void Add(Client client);
    void Remove(Client client);
    Client? FindById(string id);
    List<Client> GetAll();
}

