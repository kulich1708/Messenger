using Messenger.Application.Abstractions;
using Messenger.Domain;

namespace Messenger.Application.Services;

public class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService)
{
    public async Task<(User User, string Token)> RegisterAsync(
        string login,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new DomainException("Пароль должен быть не короче 6 символов.");

        if (await users.ExistsByLoginAsync(login.Trim(), cancellationToken))
            throw new DomainException("Логин уже занят.");

        var user = User.Create(login, passwordHasher.Hash(password));
        await users.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (user, jwtTokenService.CreateToken(user));
    }

    public async Task<(User User, string Token)> LoginAsync(
        string login,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await users.GetByLoginAsync(login.Trim(), cancellationToken)
            ?? throw new DomainException("Неверный логин или пароль.");

        if (!passwordHasher.Verify(password, user.PasswordHash))
            throw new DomainException("Неверный логин или пароль.");

        return (user, jwtTokenService.CreateToken(user));
    }
}
