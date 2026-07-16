using Messenger.Application.Abstractions;
using Messenger.Domain;

namespace Messenger.Application.Services;

public class ProfileService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    ICurrentUser currentUser)
{
    public async Task<User> GetMeAsync(CancellationToken cancellationToken = default)
    {
        return await users.GetByIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new DomainException("Пользователь не найден.");
    }

    public async Task<(User User, string Token)> ChangeLoginAsync(
        string newLogin,
        CancellationToken cancellationToken = default)
    {
        var user = await GetMeAsync(cancellationToken);
        var normalized = newLogin.Trim();

        if (user.Login == normalized)
            return (user, jwtTokenService.CreateToken(user));

        if (await users.ExistsByLoginAsync(normalized, user.Id, cancellationToken))
            throw new DomainException("Логин уже занят.");

        user.ChangeLogin(normalized);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (user, jwtTokenService.CreateToken(user));
    }

    public async Task ChangePasswordAsync(
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw new DomainException("Новый пароль должен быть не короче 6 символов.");

        var user = await GetMeAsync(cancellationToken);

        if (!passwordHasher.Verify(currentPassword, user.PasswordHash))
            throw new DomainException("Неверный текущий пароль.");

        user.ChangePasswordHash(passwordHasher.Hash(newPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
