using System.Security.Claims;
using Dreamflykit.Application.Identity.Models;

namespace Dreamflykit.Application.Identity.Interfaces;

public interface IUserProfileLookupService
{
    Task<UserProfileDto?> GetByPrincipalAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
    Task<UserProfileDto?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsTwoFactorEnabledAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
}
