using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using ChatClient.Models;
using ChatClient.Networking;

namespace ChatClient.Repositories;

public interface IUpdateRepository
{
    Task<IEnumerable<Update>> GetUpdatesAsync();
}

public class UpdateRepository : Repository, IUpdateRepository
{
    public UpdateRepository(INetworkClient client) : base(client)
    {
    }

    public async Task<IEnumerable<Update>> GetUpdatesAsync()
    {
        var request = new { method = "getUpdates" };
        var response = await SendRequestAsync(request);

        if (!string.IsNullOrEmpty(response))
        {
            var jsonDocument = JsonDocument.Parse(response);
            if (jsonDocument.RootElement.TryGetProperty("updates", out var updatesElement))
            {
                return JsonSerializer.Deserialize<IEnumerable<Update>>(updatesElement.GetRawText()) ?? new List<Update>();
            }
        }

        return new List<Update>();
    }
}