using System.Net.Sockets;
using System.IO;

namespace ChatClient.Networking;

public class TcpNetworkClient : INetworkClient
{
    private readonly TcpClient _client;

    public TcpNetworkClient()
    {
        _client = new TcpClient();
    }

    public Stream Stream => _client.GetStream();

    public void Connect(string host, int port)
    {
        _client.Connect(host, port);
    }

    public void Close()
    {
        try
        {
            _client.Close();
        }
        catch
        {
            // ignore
        }
    }
}
