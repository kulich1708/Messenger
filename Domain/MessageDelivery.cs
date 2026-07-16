namespace Messenger.Domain;

public class MessageDelivery
{
    public int MessageId { get; private set; }
    public int UserId { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public Message Message { get; private set; } = null!;

    private MessageDelivery()
    {
    }

    public static MessageDelivery Create(int userId)
    {
        return new MessageDelivery
        {
            UserId = userId,
            Status = DeliveryStatus.Sent,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public bool MarkDelivered()
    {
        if (Status >= DeliveryStatus.Delivered)
            return false;

        Status = DeliveryStatus.Delivered;
        UpdatedAt = DateTime.UtcNow;
        return true;
    }

    public bool MarkRead()
    {
        if (Status >= DeliveryStatus.Read)
            return false;

        Status = DeliveryStatus.Read;
        UpdatedAt = DateTime.UtcNow;
        return true;
    }
}
