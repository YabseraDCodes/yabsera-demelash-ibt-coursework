using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly TokenService _tokenService;

    public AuthController(TokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public IActionResult Register(RegisterRequest request)
    {
        if (UserData.FindByPhone(request.Phone!) is not null)
        {
            return Conflict(ApiProblemDetails.Create(
                "PHONE_ALREADY_REGISTERED", 409, "Phone number already registered",
                "An account already uses this phone number.", HttpContext.Request.Path,
                traceId: HttpContext.TraceIdentifier));
        }

        var user = new User
        {
            FullName = request.FullName!,
            Phone = request.Phone!,
            Role = "Customer"
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password!);
        UserData.Add(user);

        var response = new UserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Phone = user.Phone,
            Role = user.Role
        };

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public IActionResult Login(LoginRequest request)
    {
        var user = UserData.FindByPhone(request.Phone!);
        if (user is null)
        {
            return InvalidLogin();
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.Password!);
        if (result == PasswordVerificationResult.Failed)
        {
            return InvalidLogin();
        }

        return Ok(CreateTokenResponse(user));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public IActionResult Refresh(RefreshTokenRequest request)
    {
        var oldToken = RefreshTokenData.Find(request.RefreshToken!);
        if (oldToken is null)
        {
            return InvalidRefreshToken();
        }

        if (oldToken.RevokedUtc is not null)
        {
            RefreshTokenData.RevokeAllForUser(oldToken.UserId);
            return InvalidRefreshToken();
        }

        if (!oldToken.IsActive)
        {
            return InvalidRefreshToken();
        }

        var user = UserData.FindById(oldToken.UserId);
        if (user is null)
        {
            return InvalidRefreshToken();
        }

        var newRefreshToken = _tokenService.CreateRefreshToken(user.Id);
        oldToken.RevokedUtc = DateTime.UtcNow;
        oldToken.ReplacedBy = newRefreshToken.Token;
        RefreshTokenData.Tokens.Add(newRefreshToken);

        return Ok(new TokenResponse
        {
            AccessToken = _tokenService.CreateAccessToken(user),
            RefreshToken = newRefreshToken.Token
        });
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult Logout(RefreshTokenRequest request)
    {
        var refreshToken = RefreshTokenData.Find(request.RefreshToken!);
        if (refreshToken is not null && refreshToken.IsActive)
        {
            refreshToken.RevokedUtc = DateTime.UtcNow;
        }

        return NoContent();
    }

    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public IActionResult ChangePassword(ChangePasswordRequest request)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var user = UserData.FindById(userId);
        if (user is null)
        {
            return Unauthorized();
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.CurrentPassword!);
        if (result == PasswordVerificationResult.Failed)
        {
            return BadRequest(ApiProblemDetails.Create(
                "CURRENT_PASSWORD_INVALID", 400, "Current password is incorrect",
                "Enter the current password for this account.", HttpContext.Request.Path,
                traceId: HttpContext.TraceIdentifier));
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword!);
        RefreshTokenData.RevokeAllForUser(user.Id);
        return NoContent();
    }

    private TokenResponse CreateTokenResponse(User user)
    {
        var refreshToken = _tokenService.CreateRefreshToken(user.Id);
        RefreshTokenData.Tokens.Add(refreshToken);

        return new TokenResponse
        {
            AccessToken = _tokenService.CreateAccessToken(user),
            RefreshToken = refreshToken.Token
        };
    }

    private IActionResult InvalidLogin()
    {
        return Unauthorized(ApiProblemDetails.Create(
            "INVALID_CREDENTIALS", 401, "Invalid phone or password",
            "The phone number or password is incorrect.", HttpContext.Request.Path,
            traceId: HttpContext.TraceIdentifier));
    }

    private IActionResult InvalidRefreshToken()
    {
        return Unauthorized(ApiProblemDetails.Create(
            "INVALID_REFRESH_TOKEN", 401, "Refresh token is invalid",
            "Log in again to continue.", HttpContext.Request.Path,
            traceId: HttpContext.TraceIdentifier));
    }
}
