namespace ChatClient.Networking;

using System.IO;

public interface INetworkClient
{
    Stream Stream { get; }
    void Connect(string host, int port);
    void Close();
}
