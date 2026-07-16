using Messenger.Api.Contracts;
using Messenger.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Messenger.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController(ProfileService profileService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProfileDto>> GetMe(CancellationToken cancellationToken)
    {
        var user = await profileService.GetMeAsync(cancellationToken);
        return Ok(new ProfileDto(user.Id, user.Login, user.CreatedAt));
    }

    [HttpPut("login")]
    public async Task<ActionResult<AuthResponse>> ChangeLogin(
        [FromBody] ChangeLoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await profileService.ChangeLoginAsync(request.Login, cancellationToken);
        return Ok(result.ToAuthResponse());
    }

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await profileService.ChangePasswordAsync(
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        return NoContent();
    }
}
