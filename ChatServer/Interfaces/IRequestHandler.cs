using ChatServer.Models;

namespace ChatServer.Interfaces;

public interface IRequestHandler
{
    string ProcessRequest(string json, Client client);
}
