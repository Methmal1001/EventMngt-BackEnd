using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>The signed-in user's own profile and preferences.</summary>
[Route("api/v{version:apiVersion}/me")]
[Authorize]
public sealed class ProfileController(IUserService users) : ApiControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Get(CancellationToken ct) => Success(await users.MyProfileAsync(ct));

    [HttpPut("profile")]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Update(UpdateProfileRequest request, CancellationToken ct) => Success(await users.UpdateMyProfileAsync(request, ct), "Profile saved.");

    [HttpPut("preferences")]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Preferences(UpdatePreferencesRequest request, CancellationToken ct) => Success(await users.UpdateMyPreferencesAsync(request, ct), "Preferences saved.");

    /// <summary>"Delete my account": deactivates it (IsActiveStatus = false) and signs out everywhere. Needs the password and the word DELETE.</summary>
    [HttpPost("close-account")]
    public async Task<ActionResult<ApiResponse<object>>> Close(CloseAccountRequest request, CancellationToken ct)
    {
        await users.CloseMyAccountAsync(request, ct);
        return Done("Your account was closed.");
    }
}
