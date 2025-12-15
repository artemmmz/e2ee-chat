using System;
using System.Threading.Tasks;
using System.Text.Json;
using ChatClient.Networking;

namespace ChatClient.Repositories;

public interface IAuthRepository
{
    Task<string> ConnectAsync(string publicKey);
}

public class AuthRepository : Repository, IAuthRepository
{
    public AuthRepository(INetworkClient client) : base(client)
    {
    }

    public async Task<string> ConnectAsync(string publicKey)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(publicKey))
            {
                throw new ArgumentException("Public key cannot be null or empty.", nameof(publicKey));
            }

            var request = new { method = "connect", publicKey };
            string rawResponse = await SendRequestAsync(request);

            using JsonDocument doc = JsonDocument.Parse(rawResponse);
            if (doc.RootElement.TryGetProperty("id", out JsonElement idElement))
            {
                return idElement.GetString() ?? string.Empty;
            }

            return string.Empty;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during connection: {ex.Message}");
            return string.Empty;
        }
    }
}