using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ChatClient.Networking;
using System.IO;

namespace ChatClient.Repositories;

public abstract class Repository
{
    protected readonly Stream Stream;

    protected Repository(INetworkClient client)
    {
        Stream = client.Stream;
    }

    protected async Task<string> SendRequestAsync(object request)
    {
        try
        {
            string jsonRequest = JsonSerializer.Serialize(request);
            byte[] data = Encoding.UTF8.GetBytes(jsonRequest);
            await Stream.WriteAsync(data, 0, data.Length);

            byte[] buffer = new byte[8192];
            int bytesRead = await Stream.ReadAsync(buffer, 0, buffer.Length);
            string response = Encoding.UTF8.GetString(buffer, 0, bytesRead);
            Console.WriteLine("Raw JSON response: " + response);
            return response;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during request: {ex.Message}");
            return string.Empty;
        }
    }
}
