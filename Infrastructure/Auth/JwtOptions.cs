namespace Messenger.Infrastructure.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = null!;
    public int ExpiresMinutes { get; set; } = 60;
}
