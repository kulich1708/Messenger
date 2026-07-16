namespace Messenger.Domain;

public class User
{
    public int Id { get; private set; }
    public string Login { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public List<ChatParticipant> Participations { get; private set; } = [];
    public List<Message> Messages { get; private set; } = [];

    private User()
    {
    }

    public static User Create(string login, string passwordHash)
    {
        var normalizedLogin = NormalizeLogin(login);

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Хеш пароля обязателен.");

        return new User
        {
            Login = normalizedLogin,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void ChangeLogin(string login)
    {
        Login = NormalizeLogin(login);
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Хеш пароля обязателен.");

        PasswordHash = passwordHash;
    }

    private static string NormalizeLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            throw new DomainException("Логин обязателен.");

        var normalized = login.Trim();
        if (normalized.Length is < 3 or > 100)
            throw new DomainException("Логин должен быть от 3 до 100 символов.");

        return normalized;
    }
}
