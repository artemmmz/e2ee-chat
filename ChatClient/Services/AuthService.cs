using System;
using System.Threading.Tasks;
using ChatClient.Models;
using ChatClient.Repositories;
using CommunityToolkit.Mvvm.Messaging;
using ChatCore;

namespace ChatClient.Services;

public interface IAuthService
{
    User? CurrentUser { get; }
    bool IsAuthenticated { get; }
    Task LogoutAsync();
    Task<string> ConnectAsync(string publicKey);

    string AuthId { get; }

    Task<string> InitializeAndConnectAsync(KeyPair keyPair);
}

public class AuthService : IAuthService
{
    private User? _currentUser;
    private readonly IMessenger _messenger;
    private readonly IAuthRepository _authRepository;

    public string AuthId { get; private set; } = string.Empty;

    public User? CurrentUser => _currentUser;
    public bool IsAuthenticated => _currentUser != null;

    public AuthService(IMessenger messenger, IAuthRepository authRepository)
    {
        _messenger = messenger;
        _authRepository = authRepository;
    }

    public async Task<bool> TryLogin()
    {
        // Placeholder for session validation logic
        return await Task.FromResult(false);
    }

    public async Task LogoutAsync()
    {
        _currentUser = null;
        _messenger.Send(new LogoutMessage());
        await Task.CompletedTask;
    }

    public async Task<string> ConnectAsync(string publicKey)
    {
        return await _authRepository.ConnectAsync(publicKey);
    }

    public async Task<string> InitializeAndConnectAsync(KeyPair keyPair)
    {
        string publicKeyBase64;
        try
        {
            var lines = keyPair.PublicKeyPem.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var sb = new System.Text.StringBuilder();
            foreach (var line in lines)
            {
                if (line.StartsWith("-----")) continue;
                sb.Append(line);
            }
            var der = Convert.FromBase64String(sb.ToString());
            publicKeyBase64 = Convert.ToBase64String(der);
        }
        catch
        {
            publicKeyBase64 = string.Empty;
        }

        if (!string.IsNullOrEmpty(publicKeyBase64))
        {
            try
            {
                AuthId = await _authRepository.ConnectAsync(publicKeyBase64);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send public key during service initialization: {ex.Message}");
                AuthId = string.Empty;
            }
        }

        return AuthId;
    }
}
