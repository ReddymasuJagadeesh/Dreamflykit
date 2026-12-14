using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Identity;

public sealed class AdminUserService : IAdminUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public AdminUserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IReadOnlyList<AdminUserSummary>> GetUsersAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _userManager.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

        var usersRaw = await query
            .OrderBy(u => u.FirstName)
            .Take(100)
            .ToListAsync(cancellationToken);

        var list = new List<AdminUserSummary>();
        foreach (var u in usersRaw)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var isLocked = await _userManager.IsLockedOutAsync(u);
            var lockoutEnd = u.LockoutEnd?.UtcDateTime;

            list.Add(new AdminUserSummary
            {
                UserId = u.Id,
                Email = u.Email ?? "N/A",
                FullName = $"{u.FirstName} {u.LastName}".Trim(),
                PhoneNumber = u.PhoneNumber ?? "N/A",
                Roles = roles.ToList(),
                IsLockedOut = isLocked,
                IsActive = u.IsActive,
                LockoutEnd = lockoutEnd
            });
        }

        return list;
    }

    public async Task<AdminActionResult> AssignRoleAsync(
        Guid userId,
        string roleName,
        bool assign,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return AdminActionResult.NotFound();
        }

        if (user.Email == "superadmin@dreamflykit.com" && roleName == "SuperAdmin" && !assign)
        {
            return AdminActionResult.Fail("Cannot revoke SuperAdmin role from root super administrator account.");
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            return AdminActionResult.Fail($"Role '{roleName}' does not exist.");
        }

        if (assign)
        {
            if (!await _userManager.IsInRoleAsync(user, roleName))
            {
                await _userManager.AddToRoleAsync(user, roleName);
                return AdminActionResult.Ok($"Role '{roleName}' assigned to {user.Email}.");
            }
        }
        else
        {
            if (await _userManager.IsInRoleAsync(user, roleName))
            {
                await _userManager.RemoveFromRoleAsync(user, roleName);
                return AdminActionResult.Ok($"Role '{roleName}' removed from {user.Email}.");
            }
        }

        return AdminActionResult.Ok();
    }

    public async Task<AdminActionResult> ToggleLockAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return AdminActionResult.NotFound();
        }

        if (user.Email == "superadmin@dreamflykit.com")
        {
            return AdminActionResult.Fail("Root super administrator account cannot be locked.");
        }

        var isLocked = await _userManager.IsLockedOutAsync(user);
        if (isLocked)
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            return AdminActionResult.Ok($"Account {user.Email} unlocked.");
        }

        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        return AdminActionResult.Ok($"Account {user.Email} locked.");
    }
}
