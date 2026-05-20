using System.ComponentModel.DataAnnotations;

namespace StockManagement.API.Contracts.Auth;

public sealed class ResetPasswordRequest
{
    [Required]
    [EmailAddress]
    public required string Email { get; set; }

    [Required]
    public required string Token { get; set; }

    [Required]
    public required string NewPassword { get; set; }
}
