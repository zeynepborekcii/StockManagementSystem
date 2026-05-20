using System.ComponentModel.DataAnnotations;

namespace StockManagement.API.Contracts.Auth;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public required string Email { get; set; }
}
