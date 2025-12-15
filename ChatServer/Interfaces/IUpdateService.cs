using System.Collections.Generic;
using ChatServer.Models;

namespace ChatServer.Interfaces;
public interface IUpdateService
{
    void BroadcastContacts();
    void AddUpdate(string clientId, Update update);
    List<Update> GetUpdates(string clientId);
    void RemoveUpdatesForClient(string clientId);
}
