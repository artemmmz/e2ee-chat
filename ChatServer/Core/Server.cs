using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ChatServer.Models;
using ChatServer.Interfaces;
using ChatServer.Repositories;
using ChatServer.Services;
using ChatServer.Handlers;

namespace ChatServer.Core;

public class Server
{
    private readonly TcpListener _listener;
    private readonly IClientRepository _clientRepository;
    private readonly IRequestHandler _requestHandler;
    private readonly IUpdateService _updateService;

    private CancellationTokenSource? _cts;

    public Server(int port)
    {
        var repo = new ClientRepository();
        var updateService = new UpdateService(repo);

        _listener = new TcpListener(IPAddress.Any, port);
        _clientRepository = repo;
        _updateService = updateService;
        _requestHandler = new RequestHandler(_clientRepository, _updateService);
    }

    public Server(IClientRepository clientRepository, IUpdateService updateService, int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
        _clientRepository = clientRepository;
        _updateService = updateService;
        _requestHandler = new RequestHandler(_clientRepository, _updateService);
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _listener.Start();
        Console.WriteLine($"Server started on {_listener.LocalEndpoint}");

        try
        {
            while (!_cts.Token.IsCancellationRequested)
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(_cts.Token);
                var client = new Client(tcpClient);
                _clientRepository.Add(client);
                _ = Task.Run(() => HandleClientAsync(client), _cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // expected during shutdown
        }
        finally
        {
            _listener.Stop();
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
    }

    private async Task HandleClientAsync(Client client)
    {
        var stream = client.TcpClient.GetStream();
        var buffer = new byte[4096];

        try
        {
            while (client.TcpClient.Connected)
            {
                var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) break;

                var json = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                var response = _requestHandler.ProcessRequest(json, client);

                if (!string.IsNullOrEmpty(response))
                {
                    var responseBytes = Encoding.UTF8.GetBytes(response);
                    await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling client {client.Id}: {ex.Message}");
        }
        finally
        {
            _clientRepository.Remove(client);
            try
            {
                client.TcpClient.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error closing client socket: {ex.Message}");
            }

            _updateService.BroadcastContacts();
            Console.WriteLine($"Client disconnected: {client.Id}");
        }
    }
}
