using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using ChatClient.Models;
using ChatClient.Networking;

namespace ChatClient.Repositories;

public interface IContactRepository
{
    Task<IEnumerable<Contact>> GetUsersAsync();
}

public class ContactRepository : Repository, IContactRepository
{
    public ContactRepository(INetworkClient client) : base(client)
    {
    }

    public async Task<IEnumerable<Contact>> GetUsersAsync()
    {
        try
        {
            var request = new { method = "getUsers" };
            string jsonResponse = await SendRequestAsync(request);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var response = JsonSerializer.Deserialize<GetUsersResponse>(jsonResponse, options);
            return response?.Users ?? new List<Contact>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching users: {ex.Message}");
            return new List<Contact>();
        }
    }

    private class GetUsersResponse
    {
        public string Method { get; set; } = string.Empty;
        public List<Contact> Users { get; set; } = new();
    }
}
