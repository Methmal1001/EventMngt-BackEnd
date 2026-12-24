using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventMngt.Api.Controllers;

/// <summary>Registration, login, token refresh, logout, password and email flows.</summary>
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController(IAuthService auth) : ApiControllerBase
{
    /// <summary>Create a customer or vendor account. Returns tokens, like login.</summary>
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(RegisterRequest request, CancellationToken ct) => CreatedData(await auth.RegisterAsync(request, ct), "Account created.");

    /// <summary>Sign in. 5 wrong passwords lock the account for 15 minutes.</summary>
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginRequest request, CancellationToken ct) => Success(await auth.LoginAsync(request, ct));

    /// <summary>Swap a refresh token for a new pair. Re-using an old refresh token signs out that whole session.</summary>
    [HttpPost("refresh"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(RefreshRequest request, CancellationToken ct) => Success(await auth.RefreshAsync(request, ct));

    /// <summary>End this session (revokes the refresh token).</summary>
    [HttpPost("logout"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<object>>> Logout(RefreshRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return Done("Signed out.");
    }

    /// <summary>End every session of the current user.</summary>
    [HttpPost("logout-all"), Authorize]
    public async Task<ActionResult<ApiResponse<object>>> LogoutAll(CancellationToken ct)
    {
        await auth.LogoutAllAsync(ct);
        return Done("Signed out on all devices.");
    }

    [HttpPost("change-password"), Authorize]
    public async Task<ActionResult<ApiResponse<object>>> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        await auth.ChangePasswordAsync(request, ct);
        return Done("Password changed. Other sessions were signed out.");
    }

    /// <summary>Always answers the same way, so it can't be used to find out which emails have accounts.</summary>
    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<ActionResult<ApiResponse<object>>> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(request, ct);
        return Done("If that email has an account, a reset link is on its way.");
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<ActionResult<ApiResponse<object>>> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(request, ct);
        return Done("Password reset. Please sign in.");
    }

    [HttpPost("confirm-email"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<ActionResult<ApiResponse<object>>> ConfirmEmail(ConfirmEmailRequest request, CancellationToken ct)
    {
        await auth.ConfirmEmailAsync(request, ct);
        return Done("Email confirmed.");
    }

    [HttpPost("resend-confirmation"), Authorize]
    public async Task<ActionResult<ApiResponse<object>>> ResendConfirmation(CancellationToken ct)
    {
        await auth.ResendConfirmationAsync(ct);
        return Done("Confirmation email sent.");
    }

    /// <summary>The signed-in user.</summary>
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<ApiResponse<AuthUserDto>>> Me(CancellationToken ct) => Success(await auth.MeAsync(ct));
}
