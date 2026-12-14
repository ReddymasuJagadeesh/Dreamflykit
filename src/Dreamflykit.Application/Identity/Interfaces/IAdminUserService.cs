using Dreamflykit.Application.Identity.Models;

namespace Dreamflykit.Application.Identity.Interfaces;

public interface IAdminUserService
{
    Task<IReadOnlyList<AdminUserSummary>> GetUsersAsync(string? search, CancellationToken cancellationToken = default);
    Task<AdminActionResult> AssignRoleAsync(Guid userId, string roleName, bool assign, CancellationToken cancellationToken = default);
    Task<AdminActionResult> ToggleLockAsync(Guid userId, CancellationToken cancellationToken = default);
}
