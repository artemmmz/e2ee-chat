namespace ChatClient.Models;

public class AuthenticatedMessage
{
    public User User { get; }

    public AuthenticatedMessage(User user)
    {
        User = user;
    }
}
