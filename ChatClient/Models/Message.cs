using System;
using ChatClient.ViewModels;

namespace ChatClient.Models;

public class Message : ViewModelBase
{
    private string _messageId = string.Empty;

    public string MessageId
    {
        get => _messageId;
        set => SetProperty(ref _messageId, value);
    } 
    
    private string _text = string.Empty;
    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    private string _timeString = string.Empty;
    public string TimeString
    {
        get => _timeString;
        set => SetProperty(ref _timeString, value);
    }

    private string _sentById = string.Empty;
    public string SentById
    {
        get => _sentById;
        set => SetProperty(ref _sentById, value);
    }

    public bool IsSentByMe => SentById == string.Empty;

    public string FromId { get; init; } = string.Empty;
    public string ToId { get; init; } = string.Empty;
    public string Ciphertext { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string FromName { get; init; } = string.Empty;
    public string Nonce { get; init; } = string.Empty;
    public string Tag { get; init; } = string.Empty;
}
