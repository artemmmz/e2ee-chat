using ChatClient.ViewModels;

namespace ChatClient.Models;

public class Contact
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Message? LastMessage { get; set; } = null;

    public string PublicKey { get; set; } = string.Empty;
}
