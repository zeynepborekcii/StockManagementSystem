using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using StockManagement.Domain.Constants;
using StockManagement.Domain.Entities.Identity;

namespace StockManagement.Infrastructure.Identity;

public sealed class IdentityDataSeeder
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SeedOptions _seedOptions;

    public IdentityDataSeeder(
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        IOptions<SeedOptions> seedOptions)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _seedOptions = seedOptions.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            }
        }

        if (string.IsNullOrWhiteSpace(_seedOptions.SuperAdmin.Email) ||
            string.IsNullOrWhiteSpace(_seedOptions.SuperAdmin.Password))
        {
            return;
        }

        var existingUser = await _userManager.FindByEmailAsync(_seedOptions.SuperAdmin.Email);

        if (existingUser is null)
        {
            var user = new ApplicationUser
            {
                UserName = _seedOptions.SuperAdmin.Email,
                Email = _seedOptions.SuperAdmin.Email,
                FirstName = _seedOptions.SuperAdmin.FirstName,
                LastName = _seedOptions.SuperAdmin.LastName,
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(user, _seedOptions.SuperAdmin.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Failed to seed super admin user: {errors}");
            }

            await _userManager.AddToRoleAsync(user, RoleNames.SuperAdmin);
        }
        else
        {
            var roles = await _userManager.GetRolesAsync(existingUser);

            if (!roles.Contains(RoleNames.SuperAdmin, StringComparer.OrdinalIgnoreCase))
            {
                await _userManager.AddToRoleAsync(existingUser, RoleNames.SuperAdmin);
            }
        }
    }
}
