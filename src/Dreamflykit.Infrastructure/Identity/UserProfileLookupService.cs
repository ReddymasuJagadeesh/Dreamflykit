using System.Security.Claims;
using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Microsoft.AspNetCore.Identity;

namespace Dreamflykit.Infrastructure.Identity;

public sealed class UserProfileLookupService : IUserProfileLookupService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserProfileLookupService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<UserProfileDto?> GetByPrincipalAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(principal);
        return user is null ? null : await MapAsync(user);
    }

    public async Task<UserProfileDto?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : await MapAsync(user);
    }

    public async Task<bool> IsTwoFactorEnabledAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(principal);
        return user is null || user.TwoFactorEnabled;
    }

    internal async Task<UserProfileDto> MapAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new UserProfileDto
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            UserName = user.UserName ?? string.Empty,
            IsActive = user.IsActive,
            TwoFactorEnabled = user.TwoFactorEnabled,
            Roles = roles.ToList()
        };
    }
}
