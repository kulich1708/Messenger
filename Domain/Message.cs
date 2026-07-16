namespace Messenger.Domain;

public class Message
{
    public int Id { get; private set; }
    public int ChatId { get; private set; }
    public int UserId { get; private set; }
    public Guid ClientMessageId { get; private set; }
    public string Text { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public Chat Chat { get; private set; } = null!;
    public User User { get; private set; } = null!;
    public List<MessageDelivery> Deliveries { get; private set; } = [];

    private Message()
    {
    }

    public static Message Create(User author, string text, Guid clientMessageId)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Текст сообщения не может быть пустым.");

        if (clientMessageId == Guid.Empty)
            throw new DomainException("ClientMessageId обязателен.");

        return new Message
        {
            User = author,
            UserId = author.Id,
            ClientMessageId = clientMessageId,
            Text = text.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }

    public void AddDeliveryFor(int recipientUserId)
    {
        if (recipientUserId == UserId)
            return;

        if (Deliveries.Any(d => d.UserId == recipientUserId))
            return;

        Deliveries.Add(MessageDelivery.Create(recipientUserId));
    }

    public MessageDelivery? FindDelivery(int userId) =>
        Deliveries.FirstOrDefault(d => d.UserId == userId);
}
