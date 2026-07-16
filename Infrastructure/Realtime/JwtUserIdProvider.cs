using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace Messenger.Infrastructure.Realtime;

public class JwtUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirstValue("sub")
        ?? connection.User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? connection.User?.FindFirstValue("nameid");
}
