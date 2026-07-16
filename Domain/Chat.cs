namespace Messenger.Domain;

public class Chat
{
    public int Id { get; private set; }
    public string? Name { get; private set; }
    public ChatType Type { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public List<ChatParticipant> Participants { get; private set; } = [];
    public List<Message> Messages { get; private set; } = [];

    private Chat()
    {
    }

    public static Chat CreatePersonal(User first, User second)
    {
        if (ReferenceEquals(first, second) || (first.Id != 0 && first.Id == second.Id))
            throw new DomainException("Нельзя создать личный чат с самим собой.");

        var chat = new Chat
        {
            Type = ChatType.Personal,
            CreatedAt = DateTime.UtcNow
        };

        chat.Participants.Add(ChatParticipant.Create(first, ParticipantRole.Writer));
        chat.Participants.Add(ChatParticipant.Create(second, ParticipantRole.Writer));
        return chat;
    }

    public static Chat CreateGroup(string name, User owner)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Название группового чата обязательно.");

        var chat = new Chat
        {
            Type = ChatType.Group,
            Name = name.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        chat.Participants.Add(ChatParticipant.Create(owner, ParticipantRole.Owner));
        return chat;
    }

    public void AddParticipant(User user, ParticipantRole role, User actor)
    {
        EnsureGroup();
        EnsureOwner(actor);

        if (role == ParticipantRole.Owner)
            throw new DomainException("Владелец уже есть.");

        if (Participants.Any(p => p.UserId == user.Id))
            throw new DomainException("Пользователь уже в чате.");

        Participants.Add(ChatParticipant.Create(user, role));
    }

    public void RemoveParticipant(User user, User actor)
    {
        EnsureGroup();
        EnsureOwner(actor);

        var participant = FindParticipant(user.Id)
            ?? throw new DomainException("Пользователь не в чате.");

        if (participant.Role == ParticipantRole.Owner)
            throw new DomainException("Нельзя удалить владельца.");

        Participants.Remove(participant);
    }

    public Message SendMessage(User author, string text, Guid clientMessageId)
    {
        var participant = FindParticipant(author.Id)
            ?? throw new DomainException("Пользователь не в чате.");

        if (!participant.CanWrite())
            throw new DomainException("Недостаточно прав для отправки.");

        var message = Message.Create(author, text, clientMessageId);

        foreach (var other in Participants.Where(p => p.UserId != author.Id))
            message.AddDeliveryFor(other.UserId);

        Messages.Add(message);
        return message;
    }

    public ChatParticipant? FindParticipant(int userId) =>
        Participants.FirstOrDefault(p => p.UserId == userId);

    private void EnsureGroup()
    {
        if (Type != ChatType.Group)
            throw new DomainException("Операция только для группового чата.");
    }

    private void EnsureOwner(User actor)
    {
        var participant = FindParticipant(actor.Id);

        if (participant is null || !participant.CanManage())
            throw new DomainException("Только владелец может управлять чатом.");
    }
}
