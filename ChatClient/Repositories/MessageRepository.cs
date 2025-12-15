using System.Threading.Tasks;
using System.Text.Json;
using ChatClient.Networking;

namespace ChatClient.Repositories;

public interface IMessageRepository
{
    Task SendMessageAsync(string messageId, string targetId, string packageJson);
}

public class MessageRepository : Repository, IMessageRepository
{
    public MessageRepository(INetworkClient client) : base(client)
    {
    }

    public async Task SendMessageAsync(string messageId, string targetId, string packageJson)
    {

        var message = new
        {
            method = "message",
            messageId,
            targetId,
            package = packageJson
        };

        await SendRequestAsync(message);
    }
}
