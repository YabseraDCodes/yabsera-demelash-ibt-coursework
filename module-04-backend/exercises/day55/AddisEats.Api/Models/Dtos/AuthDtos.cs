using AddisEats.Api.Validation;
using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models.Dtos;

public class RegisterRequest
{
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string? FullName { get; set; }

    [Required]
    [EthiopianMobile]
    public string? Phone { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string? Password { get; set; }
}

public class LoginRequest
{
    [Required]
    [EthiopianMobile]
    public string? Phone { get; set; }

    [Required]
    public string? Password { get; set; }
}

public class RefreshTokenRequest
{
    [Required]
    public string? RefreshToken { get; set; }
}

public class ChangePasswordRequest
{
    [Required]
    public string? CurrentPassword { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string? NewPassword { get; set; }
}

public class UserResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class TokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}
