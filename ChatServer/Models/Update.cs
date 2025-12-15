namespace ChatServer.Models;

public static class UpdateType
{
    public static readonly string Empty = "EMPTY";
    public static readonly string Message = "MESSAGE";
    public static readonly string UpdateContacts = "UPDATE_CONTACTS";
}

public class Update
{
    public string Type { get; }
    public object Message { get; }

    public Update(string type, object message)
    {
        Type = type;
        Message = message;
    }
}

