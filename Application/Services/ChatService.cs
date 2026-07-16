using Messenger.Application.Abstractions;
using Messenger.Domain;

namespace Messenger.Application.Services;

public class ChatService(
    IChatRepository chats,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<Chat>> GetMyChatsAsync(CancellationToken cancellationToken = default) =>
        await chats.GetForUserAsync(currentUser.UserId, cancellationToken);

    public async Task<Chat> CreatePersonalAsync(int otherUserId, CancellationToken cancellationToken = default)
    {
        var me = await GetCurrentUserAsync(cancellationToken);
        var other = await users.GetByIdAsync(otherUserId, cancellationToken)
            ?? throw new DomainException("Пользователь не найден.");

        var existing = await chats.FindPersonalChatAsync(me.Id, other.Id, cancellationToken);
        if (existing is not null)
            return existing;

        var chat = Chat.CreatePersonal(me, other);
        await chats.AddAsync(chat, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return chat;
    }

    public async Task<Chat> CreateGroupAsync(string name, CancellationToken cancellationToken = default)
    {
        var me = await GetCurrentUserAsync(cancellationToken);
        var chat = Chat.CreateGroup(name, me);

        await chats.AddAsync(chat, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return chat;
    }

    public async Task AddParticipantAsync(
        int chatId,
        int userId,
        ParticipantRole role,
        CancellationToken cancellationToken = default)
    {
        var me = await GetCurrentUserAsync(cancellationToken);
        var chat = await GetChatWithParticipantsAsync(chatId, cancellationToken);
        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new DomainException("Пользователь не найден.");

        chat.AddParticipant(user, role, me);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveParticipantAsync(
        int chatId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var me = await GetCurrentUserAsync(cancellationToken);
        var chat = await GetChatWithParticipantsAsync(chatId, cancellationToken);
        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new DomainException("Пользователь не найден.");

        chat.RemoveParticipant(user, me);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task EnsureCanAccessAsync(int chatId, CancellationToken cancellationToken = default)
    {
        var chat = await GetChatWithParticipantsAsync(chatId, cancellationToken);

        if (chat.FindParticipant(currentUser.UserId) is null)
            throw new DomainException("Нет доступа к чату.");
    }

    private async Task<User> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        return await users.GetByIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new DomainException("Пользователь не найден.");
    }

    private async Task<Chat> GetChatWithParticipantsAsync(int chatId, CancellationToken cancellationToken)
    {
        return await chats.GetByIdWithParticipantsAsync(chatId, cancellationToken)
            ?? throw new DomainException("Чат не найден.");
    }
}
