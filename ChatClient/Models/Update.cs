using System.Text.Json;

namespace ChatClient.Models;

public static class UpdateType
{
    public static readonly string Empty = "EMPTY";
    public static readonly string Message = "MESSAGE";
    public static readonly string UpdateContacts = "UPDATE_CONTACTS";
}

public class Update
{
    public string Type { get; }
    public JsonElement Message { get; }

    public Update(string type, JsonElement message)
    {
        Type = type;
        Message = message;
    }
}
