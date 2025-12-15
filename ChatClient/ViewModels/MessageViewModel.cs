using System;
using ChatClient.Models;

namespace ChatClient.ViewModels;

public class MessageViewModel : ViewModelBase
{
    public string FromId { get; }

    public string ToId { get; }

    public string Content { get; }

    public DateTime Timestamp { get; }
    public bool IsSentByMe { get; }

    public MessageViewModel(string fromId, string toId, string content, DateTime timestamp, string currentUserId)
    {
        FromId = fromId;
        ToId = toId;
        Content = content;
        Timestamp = timestamp;
        IsSentByMe = fromId == currentUserId;
    }
}
