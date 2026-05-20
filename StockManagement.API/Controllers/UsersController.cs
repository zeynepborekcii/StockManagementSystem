using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StockManagement.API.Contracts.Auth;
using StockManagement.API.Contracts.Users;
using StockManagement.Domain.Constants;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Security;
using StockManagement.Infrastructure.Persistence;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "RequireAdminRole")]
public sealed class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _dbContext;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        UserManager<ApplicationUser> userManager,
        AppDbContext dbContext,
        ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<UserListItemResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var visibleUserIds = await ResolveVisibleUserIdsAsync(cancellationToken);
        var users = await _userManager.Users
            .Where(user => visibleUserIds.Contains(user.Id))
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var responses = new List<UserListItemResponse>(users.Count);

        foreach (var user in users)
        {
            responses.Add(await MapUserListItemAsync(user, cancellationToken));
        }

        return Ok(responses);
    }

    [HttpPost]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<UserListItemResponse>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

        if (email.Length == 0)
        {
            return BadRequest("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Password is required.");
        }

        var roleByName = RoleNames.All.ToDictionary(role => role, StringComparer.OrdinalIgnoreCase);
        var allowedRoles = new HashSet<string>(RoleNames.All, StringComparer.OrdinalIgnoreCase);
        var requestedRoles = request.Roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (requestedRoles.Length == 0 || requestedRoles.Any(role => !allowedRoles.Contains(role)))
        {
            return BadRequest("One or more roles are invalid.");
        }

        var normalizedWarehouseIds = request.AssignedWarehouseIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        var includesSuperAdminRole = requestedRoles.Any(role =>
            string.Equals(role, RoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase));

        if (includesSuperAdminRole && normalizedWarehouseIds.Length > 0)
        {
            return BadRequest(new
            {
                Errors = new[]
                {
                    new
                    {
                        Field = nameof(request.AssignedWarehouseIds),
                        Message = "Warehouse assignments cannot be managed for SuperAdmin accounts."
                    }
                }
            });
        }

        if (!includesSuperAdminRole && normalizedWarehouseIds.Length == 0)
        {
            return BadRequest(new
            {
                Errors = new[]
                {
                    new
                    {
                        Field = nameof(request.AssignedWarehouseIds),
                        Message = "At least one active warehouse assignment is required for Admin/User accounts."
                    }
                }
            });
        }

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return Conflict("A user with the same email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = NullIfWhiteSpace(request.FirstName),
            LastName = NullIfWhiteSpace(request.LastName),
            EmailConfirmed = true,
            IsActive = true
        };
        var canonicalRoles = requestedRoles.Select(role => roleByName[role]).ToArray();
        ActionResult? failureResult = null;
        UserListItemResponse? createdUser = null;
        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();

        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var createResult = await _userManager.CreateAsync(user, request.Password);

            if (!createResult.Succeeded)
            {
                _logger.LogWarning(
                    "User creation failed for {Email}. Identity errors: {Errors}",
                    email,
                    string.Join("; ", createResult.Errors.Select(error => $"{error.Code}: {error.Description}")));
                failureResult = BadRequest(createResult.Errors.Select(error => error.Description));
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            var roleResult = await _userManager.AddToRolesAsync(user, canonicalRoles);

            if (!roleResult.Succeeded)
            {
                _logger.LogWarning(
                    "Role assignment failed for newly created user {UserId} ({Email}). Identity errors: {Errors}",
                    user.Id,
                    email,
                    string.Join("; ", roleResult.Errors.Select(error => $"{error.Code}: {error.Description}")));
                failureResult = BadRequest(roleResult.Errors.Select(error => error.Description));
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            if (!includesSuperAdminRole)
            {
                var assignmentResult = await ReplaceWarehouseAssignmentsAsync(user.Id, normalizedWarehouseIds, cancellationToken);

                if (assignmentResult is not null)
                {
                    _logger.LogWarning(
                        "Warehouse assignment failed for newly created user {UserId} ({Email}). Rolling back user creation.",
                        user.Id,
                        email);
                    failureResult = assignmentResult;
                    await transaction.RollbackAsync(cancellationToken);
                    return;
                }
            }

            await transaction.CommitAsync(cancellationToken);
            createdUser = await MapUserListItemAsync(user, cancellationToken);
        });

        if (failureResult is not null)
        {
            return failureResult;
        }

        if (createdUser is null)
        {
            _logger.LogError("User creation for {Email} completed without a response payload.", email);
            return StatusCode(StatusCodes.Status500InternalServerError, "User creation could not be completed.");
        }

        _logger.LogInformation(
            "Created user {UserId} ({Email}) with roles {Roles} and {WarehouseCount} warehouse assignments.",
            user.Id,
            email,
            string.Join(", ", canonicalRoles),
            normalizedWarehouseIds.Length);

        return CreatedAtAction(nameof(GetCurrent), new { }, createdUser);
    }

    [HttpPut("{id:guid}/warehouses")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<UserListItemResponse>> UpdateWarehouses(
        Guid id,
        UpdateUserWarehousesRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                Message = "User was not found."
            });
        }

        var targetRoles = await _userManager.GetRolesAsync(user);

        if (targetRoles.Any(role => string.Equals(role, RoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase)))
        {
            return BadRequest(new
            {
                Errors = new[]
                {
                    new
                    {
                        Field = nameof(request.WarehouseIds),
                        Message = "Warehouse assignments cannot be managed for SuperAdmin accounts."
                    }
                }
            });
        }

        var assignmentResult = await ReplaceWarehouseAssignmentsAsync(
            user.Id,
            request.WarehouseIds
                .Where(warehouseId => warehouseId != Guid.Empty)
                .Distinct()
                .ToArray(),
            cancellationToken);

        if (assignmentResult is not null)
        {
            return assignmentResult;
        }

        return Ok(await MapUserListItemAsync(user, cancellationToken));
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<UserListItemResponse>> UpdateStatus(Guid id, UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                Message = "User was not found."
            });
        }

        var currentUserId = _userManager.GetUserId(User);

        if (!request.IsActive && string.Equals(currentUserId, user.Id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("You cannot deactivate your own account.");
        }

        user.IsActive = request.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            return BadRequest(updateResult.Errors.Select(error => error.Description));
        }

        return Ok(await MapUserListItemAsync(user, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                Message = "User was not found."
            });
        }

        var currentUserId = _userManager.GetUserId(User);

        if (string.Equals(currentUserId, user.Id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("You cannot delete your own account.");
        }

        try
        {
            var deleteResult = await _userManager.DeleteAsync(user);

            if (!deleteResult.Succeeded)
            {
                return BadRequest(deleteResult.Errors.Select(error => error.Description));
            }
        }
        catch (DbUpdateException)
        {
            return Conflict("This user cannot be deleted because related records exist.");
        }

        return NoContent();
    }

    [HttpGet("current")]
    public async Task<ActionResult<UserProfileResponse>> GetCurrent()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(await BuildUserProfileResponseAsync(user));
    }

    private async Task<ActionResult?> ReplaceWarehouseAssignmentsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> warehouseIds,
        CancellationToken cancellationToken)
    {
        var activeWarehouseIds = await _dbContext.Warehouses
            .AsNoTracking()
            .Where(warehouse => warehouseIds.Contains(warehouse.Id) && warehouse.IsActive)
            .Select(warehouse => warehouse.Id)
            .ToListAsync(cancellationToken);

        if (activeWarehouseIds.Count != warehouseIds.Count)
        {
            return BadRequest(new
            {
                Errors = new[]
                {
                    new
                    {
                        Field = nameof(UpdateUserWarehousesRequest.WarehouseIds),
                        Message = "One or more selected warehouses are invalid."
                    }
                }
            });
        }

        var existingMappings = await _dbContext.UserWarehouseMappings
            .Where(mapping => mapping.UserId == userId)
            .ToListAsync(cancellationToken);

        _dbContext.UserWarehouseMappings.RemoveRange(existingMappings);

        foreach (var warehouseId in activeWarehouseIds)
        {
            await _dbContext.UserWarehouseMappings.AddAsync(new UserWarehouseMapping
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                WarehouseId = warehouseId,
                IsActive = true,
                IsDefault = false
            }, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    private async Task<UserProfileResponse> BuildUserProfileResponseAsync(
        ApplicationUser user,
        IEnumerable<string>? rolesOverride = null,
        CancellationToken cancellationToken = default)
    {
        var roles = rolesOverride?.ToArray() ?? (await _userManager.GetRolesAsync(user)).ToArray();
        var assignedWarehouseIds = await GetAssignedWarehouseIdsAsync(user.Id, cancellationToken);

        return new UserProfileResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = roles.ToArray(),
            AssignedWarehouseIds = assignedWarehouseIds,
            IsActive = user.IsActive
        };
    }

    private async Task<UserListItemResponse> MapUserListItemAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var assignedWarehouses = await GetAssignedWarehousesAsync(user.Id, cancellationToken);

        return new UserListItemResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = roles.ToArray(),
            AssignedWarehouseIds = assignedWarehouses.Select(warehouse => warehouse.Id).ToArray(),
            AssignedWarehouses = assignedWarehouses,
            IsActive = user.IsActive
        };
    }

    private async Task<Guid[]> ResolveVisibleUserIdsAsync(CancellationToken cancellationToken)
    {
        if (User.IsInRole(RoleNames.SuperAdmin))
        {
            return await _userManager.Users
                .AsNoTracking()
                .Select(user => user.Id)
                .ToArrayAsync(cancellationToken);
        }

        var currentUserId = _userManager.GetUserId(User);

        if (!Guid.TryParse(currentUserId, out var parsedCurrentUserId))
        {
            return [];
        }

        var currentWarehouseIds = await GetAssignedWarehouseIdsAsync(parsedCurrentUserId, cancellationToken);

        if (currentWarehouseIds.Length == 0)
        {
            return [];
        }

        return await _dbContext.UserWarehouseMappings
            .AsNoTracking()
            .Where(mapping =>
                mapping.IsActive &&
                mapping.Warehouse != null &&
                mapping.Warehouse.IsActive &&
                currentWarehouseIds.Contains(mapping.WarehouseId))
            .Select(mapping => mapping.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    private Task<Guid[]> GetAssignedWarehouseIdsAsync(Guid userId, CancellationToken cancellationToken) =>
        _dbContext.UserWarehouseMappings
            .AsNoTracking()
            .Where(mapping =>
                mapping.UserId == userId &&
                mapping.IsActive &&
                mapping.Warehouse != null &&
                mapping.Warehouse.IsActive)
            .Select(mapping => mapping.WarehouseId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

    private async Task<IReadOnlyCollection<UserWarehouseSummaryResponse>> GetAssignedWarehousesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserWarehouseMappings
            .AsNoTracking()
            .Where(mapping =>
                mapping.UserId == userId &&
                mapping.IsActive &&
                mapping.Warehouse != null &&
                mapping.Warehouse.IsActive)
            .Select(mapping => new UserWarehouseSummaryResponse
            {
                Id = mapping.WarehouseId,
                Name = mapping.Warehouse!.Name,
                Code = mapping.Warehouse.Code
            })
            .OrderBy(warehouse => warehouse.Name)
            .ToArrayAsync(cancellationToken);
    }

    private static string NormalizeEmail(string? value) =>
        value?.Trim() ?? string.Empty;

    private static string? NullIfWhiteSpace(string? value)
    {
        var trimmedValue = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmedValue) ? null : trimmedValue;
    }
}
