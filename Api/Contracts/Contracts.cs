using Messenger.Domain;

namespace Messenger.Api.Contracts;

public record RegisterRequest(string Login, string Password);
public record LoginRequest(string Login, string Password);
public record AuthResponse(int UserId, string Login, string Token);

public record ChangeLoginRequest(string Login);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record ProfileDto(int UserId, string Login, DateTime CreatedAt);

public record CreatePersonalChatRequest(int UserId);
public record CreateGroupChatRequest(string Name);
public record AddParticipantRequest(int UserId, ParticipantRole Role);

public record SendMessageRequest(string Text, Guid ClientMessageId);
public record MarkReadRequest(IReadOnlyList<int> MessageIds);

public record ChatDto(
    int Id,
    string? Name,
    string Type,
    DateTime CreatedAt,
    IReadOnlyList<ParticipantDto> Participants);

public record ParticipantDto(int UserId, string Login, string Role, DateTime JoinedAt);

public record DeliveryDto(int UserId, string Status, DateTime UpdatedAt);

public record MessageDto(
    int Id,
    int ChatId,
    int UserId,
    string Login,
    Guid ClientMessageId,
    string Text,
    DateTime CreatedAt,
    IReadOnlyList<DeliveryDto> Deliveries);

public static class ApiMappings
{
    public static ChatDto ToDto(this Chat chat) =>
        new(
            chat.Id,
            chat.Name,
            chat.Type.ToString(),
            chat.CreatedAt,
            chat.Participants
                .Select(p => new ParticipantDto(
                    p.UserId,
                    p.User?.Login ?? $"user-{p.UserId}",
                    p.Role.ToString(),
                    p.JoinedAt))
                .ToList());

    public static MessageDto ToDto(this Message message) =>
        new(
            message.Id,
            message.ChatId,
            message.UserId,
            message.User?.Login ?? $"user-{message.UserId}",
            message.ClientMessageId,
            message.Text,
            message.CreatedAt,
            message.Deliveries
                .Select(d => new DeliveryDto(d.UserId, d.Status.ToString(), d.UpdatedAt))
                .ToList());

    public static AuthResponse ToAuthResponse(this (User User, string Token) result) =>
        new(result.User.Id, result.User.Login, result.Token);
}
