using System;
using System.Net.Sockets;

namespace ChatServer.Models;

public class Client
{
    public TcpClient TcpClient { get; }
    public string Id { get; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "Аноним";
    public byte[]? PublicKey { get; set; }

    public Client(TcpClient client)
    {
        TcpClient = client;
        Name = "User_" + Id.Substring(0, 5);
    }
}
