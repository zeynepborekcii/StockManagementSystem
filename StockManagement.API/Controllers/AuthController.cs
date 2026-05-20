using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockManagement.API.Contracts.Auth;
using StockManagement.Application.Abstractions.Email;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Infrastructure.Authentication;
using StockManagement.Infrastructure.Email;
using System.Text;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IEmailSender _emailSender;
    private readonly MailSettings _mailSettings;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<AuthController> _logger;

    private static readonly HashSet<string> AllowedAvatarContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif"
    ];

    private const long MaxAvatarFileSizeInBytes = 5 * 1024 * 1024;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtTokenGenerator jwtTokenGenerator,
        IEmailSender emailSender,
        IOptions<MailSettings> mailSettings,
        IWebHostEnvironment environment,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenGenerator = jwtTokenGenerator;
        _emailSender = emailSender;
        _mailSettings = mailSettings.Value;
        _environment = environment;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);

        if (email.Length == 0 || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { Message = "Email or password is incorrect." });
        }

        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            _logger.LogWarning("Login failed for {Email}: user was not found.", email);
            return Unauthorized(new { Message = "Email or password is incorrect." });
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login blocked for inactive user {UserId} ({Email}).", user.Id, email);
            return StatusCode(StatusCodes.Status403Forbidden, new { Message = "User account is inactive." });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            _logger.LogWarning("Login failed for user {UserId} ({Email}): invalid password.", user.Id, email);
            return Unauthorized(new { Message = "Email or password is incorrect." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var tokenResult = _jwtTokenGenerator.GenerateToken(user, roles);

        return Ok(new LoginResponse
        {
            AccessToken = tokenResult.AccessToken,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            User = await BuildUserProfileResponse(user, roles)
        });
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

        if (email.Length == 0)
        {
            _logger.LogInformation("Forgot password requested with an empty email. Generic response returned.");
            return Ok(new { Message = "If the account exists, a reset email has been sent." });
        }

        var user = await _userManager.FindByEmailAsync(email);

        if (user is not null && user.IsActive && !string.IsNullOrWhiteSpace(user.Email))
        {
            try
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var resetUrl = BuildPasswordResetUrl(user.Email, encodedToken);

                await _emailSender.SendAsync(
                    user.Email,
                    "Stock Management System - Şifre Sıfırlama",
                    BuildPasswordResetHtml(resetUrl),
                    BuildPasswordResetText(resetUrl),
                    cancellationToken);

                _logger.LogInformation("Password reset email send completed for user {UserId}.", user.Id);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Password reset email could not be sent for user {UserId}. The public API response remains generic. Check MailSettings and SMTP diagnostics above.",
                    user.Id);
            }
        }
        else
        {
            _logger.LogInformation(
                "Forgot password requested for a non-existent or inactive account. Generic response returned. UserFound={UserFound}, UserActive={UserActive}",
                user is not null,
                user?.IsActive);
        }

        return Ok(new { Message = "If the account exists, a reset email has been sent." });
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var email = NormalizeEmail(request.Email);

        if (email.Length == 0 || string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest(new[] { "Email, token and new password are required." });
        }

        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
        {
            return BadRequest(new[] { "Password reset token is invalid or expired." });
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch (FormatException)
        {
            return BadRequest(new[] { "Password reset token is invalid or expired." });
        }

        var result = await _userManager.ResetPasswordAsync(user, token, request.NewPassword);

        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description));
        }

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileResponse>> Me()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(await BuildUserProfileResponse(user));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<UserProfileResponse>> UpdateProfile(UpdateProfileRequest request)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        var normalizedEmail = request.Email.Trim();

        if (normalizedEmail.Length == 0)
        {
            return BadRequest("Email is required.");
        }

        var existingUser = await _userManager.Users
            .FirstOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail.ToUpperInvariant() && candidate.Id != user.Id);

        if (existingUser is not null)
        {
            return Conflict("A user with the same email already exists.");
        }

        if (!string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            var emailResult = await _userManager.SetEmailAsync(user, normalizedEmail);

            if (!emailResult.Succeeded)
            {
                return BadRequest(emailResult.Errors.Select(error => error.Description));
            }

            var usernameResult = await _userManager.SetUserNameAsync(user, normalizedEmail);

            if (!usernameResult.Succeeded)
            {
                return BadRequest(usernameResult.Errors.Select(error => error.Description));
            }
        }

        var previousAvatarUrl = user.AvatarUrl;

        user.FirstName = NullIfWhiteSpace(request.FirstName);
        user.LastName = NullIfWhiteSpace(request.LastName);
        user.AvatarUrl = NullIfWhiteSpace(request.AvatarUrl);

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            return BadRequest(updateResult.Errors.Select(error => error.Description));
        }

        if (!string.Equals(previousAvatarUrl, user.AvatarUrl, StringComparison.OrdinalIgnoreCase))
        {
            TryDeleteLocalAvatar(previousAvatarUrl);
        }

        return Ok(await BuildUserProfileResponse(user));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description));
        }

        return NoContent();
    }

    [Authorize]
    [RequestSizeLimit(MaxAvatarFileSizeInBytes)]
    [HttpPost("avatar")]
    public async Task<ActionResult<UserProfileResponse>> UploadAvatar(IFormFile? file)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest("Avatar file is required.");
        }

        if (!AllowedAvatarContentTypes.Contains(file.ContentType))
        {
            return BadRequest("Only JPEG, PNG, WEBP, or GIF images are allowed.");
        }

        if (file.Length > MaxAvatarFileSizeInBytes)
        {
            return BadRequest("Avatar image must be 5 MB or smaller.");
        }

        var uploadsDirectory = EnsureAvatarUploadDirectory();
        var fileExtension = Path.GetExtension(file.FileName);

        if (string.IsNullOrWhiteSpace(fileExtension))
        {
            fileExtension = file.ContentType switch
            {
                "image/png" => ".png",
                "image/webp" => ".webp",
                "image/gif" => ".gif",
                _ => ".jpg"
            };
        }

        var fileName = $"{user.Id:N}-{Guid.NewGuid():N}{fileExtension.ToLowerInvariant()}";
        var filePath = Path.Combine(uploadsDirectory, fileName);

        await using (var stream = System.IO.File.Create(filePath))
        {
            await file.CopyToAsync(stream);
        }

        var previousAvatarUrl = user.AvatarUrl;
        var avatarRelativePath = $"/uploads/avatars/{fileName}";
        user.AvatarUrl = BuildAbsoluteUrl(avatarRelativePath);

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            System.IO.File.Delete(filePath);
            return BadRequest(result.Errors.Select(error => error.Description));
        }

        TryDeleteLocalAvatar(previousAvatarUrl);

        return Ok(await BuildUserProfileResponse(user));
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        var trimmedValue = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmedValue) ? null : trimmedValue;
    }

    private static string NormalizeEmail(string? value) =>
        value?.Trim() ?? string.Empty;

    private async Task<UserProfileResponse> BuildUserProfileResponse(
        ApplicationUser user,
        IEnumerable<string>? rolesOverride = null)
    {
        var roles = rolesOverride?.ToArray() ?? (await _userManager.GetRolesAsync(user)).ToArray();
        var assignedWarehouseIds = await _userManager.Users
            .Where(candidate => candidate.Id == user.Id)
            .SelectMany(candidate => candidate.UserWarehouseMappings
                .Where(mapping => mapping.IsActive && mapping.Warehouse != null && mapping.Warehouse.IsActive)
                .Select(mapping => mapping.WarehouseId))
            .Distinct()
            .ToArrayAsync();

        return new UserProfileResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            AvatarUrl = user.AvatarUrl,
            Roles = roles.ToArray(),
            AssignedWarehouseIds = assignedWarehouseIds,
            IsActive = user.IsActive
        };
    }

    private string EnsureAvatarUploadDirectory()
    {
        var webRootPath = _environment.WebRootPath;

        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            webRootPath = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        var uploadsDirectory = Path.Combine(webRootPath, "uploads", "avatars");
        Directory.CreateDirectory(uploadsDirectory);
        return uploadsDirectory;
    }

    private string BuildAbsoluteUrl(string relativePath)
    {
        return $"{Request.Scheme}://{Request.Host}{Request.PathBase}{relativePath}";
    }

    private string BuildPasswordResetUrl(string email, string token)
    {
        var frontendBaseUrl = string.IsNullOrWhiteSpace(_mailSettings.FrontendBaseUrl)
            ? "http://localhost:4200"
            : _mailSettings.FrontendBaseUrl.TrimEnd('/');

        return QueryHelpers.AddQueryString(
            $"{frontendBaseUrl}/auth/reset-password",
            new Dictionary<string, string?>
            {
                ["email"] = email,
                ["token"] = token
            });
    }

    private static string BuildPasswordResetHtml(string resetUrl)
    {
        var encodedUrl = System.Net.WebUtility.HtmlEncode(resetUrl);

        return $"""
            <p>Merhaba,</p>
            <p>Stock Management System hesabınız için şifre sıfırlama talebi aldık.</p>
            <p>Şifrenizi yenilemek için aşağıdaki bağlantıyı kullanın:</p>
            <p><a href="{encodedUrl}">Şifremi sıfırla</a></p>
            <p>Bu talebi siz oluşturmadıysanız bu e-postayı yok sayabilirsiniz.</p>
            """;
    }

    private static string BuildPasswordResetText(string resetUrl) =>
        $"""
        Merhaba,

        Stock Management System hesabınız için şifre sıfırlama talebi aldık.
        Şifrenizi yenilemek için bu bağlantıyı kullanın:
        {resetUrl}

        Bu talebi siz oluşturmadıysanız bu e-postayı yok sayabilirsiniz.
        """;

    private void TryDeleteLocalAvatar(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl))
        {
            return;
        }

        const string uploadsMarker = "/uploads/avatars/";
        var markerIndex = avatarUrl.IndexOf(uploadsMarker, StringComparison.OrdinalIgnoreCase);

        if (markerIndex < 0)
        {
            return;
        }

        var relativePath = avatarUrl[markerIndex..].TrimStart('/');
        var webRootPath = _environment.WebRootPath;

        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            webRootPath = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        var absolutePath = Path.Combine(webRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));

        if (System.IO.File.Exists(absolutePath))
        {
            System.IO.File.Delete(absolutePath);
        }
    }
}
