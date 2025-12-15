using System;
using System.Collections.Generic;

namespace ChatClient.Models;

public class User(string id, string username, string email, string token, DateTime tokenExpiry)
{
    public string Id { get; } = id;
    public string Username { get; set; } = username;
    public string Email { get; } = email;
    public string Token { get; set; } = token;
    public DateTime TokenExpiry { get; } = tokenExpiry;
}
