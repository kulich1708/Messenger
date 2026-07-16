namespace Messenger.Api.Realtime;

public record RealtimeMessageDto(
    int Id,
    int ChatId,
    int UserId,
    string Login,
    Guid ClientMessageId,
    string Text,
    DateTime CreatedAt);

public record RealtimeStatusDto(
    int ChatId,
    int MessageId,
    int RecipientUserId,
    string Status);
