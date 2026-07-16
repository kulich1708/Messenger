namespace Messenger.Domain;

public class ChatParticipant
{
    public int ChatId { get; private set; }
    public int UserId { get; private set; }
    public ParticipantRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    public Chat Chat { get; private set; } = null!;
    public User User { get; private set; } = null!;

    private ChatParticipant()
    {
    }

    public static ChatParticipant Create(User user, ParticipantRole role)
    {
        return new ChatParticipant
        {
            User = user,
            UserId = user.Id,
            Role = role,
            JoinedAt = DateTime.UtcNow
        };
    }

    public bool CanWrite() => Role is ParticipantRole.Writer or ParticipantRole.Owner;

    public bool CanManage() => Role == ParticipantRole.Owner;
}
