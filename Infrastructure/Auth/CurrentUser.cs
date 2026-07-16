using System.Security.Claims;
using Messenger.Application.Abstractions;

namespace Messenger.Infrastructure.Auth;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public int UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue("sub")
                ?? httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? httpContextAccessor.HttpContext?.User.FindFirstValue("nameid");

            if (value is null || !int.TryParse(value, out var userId))
                throw new UnauthorizedAccessException("Пользователь не авторизован.");

            return userId;
        }
    }
}
