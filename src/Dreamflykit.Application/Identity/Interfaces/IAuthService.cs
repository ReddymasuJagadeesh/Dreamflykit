using System.Security.Claims;
using Dreamflykit.Application.Identity.Models;

namespace Dreamflykit.Application.Identity.Interfaces;

public interface IAuthService
{
    Task<UserProfileDto?> GetCurrentUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
    Task<AuthSignInResult> PasswordSignInAsync(string email, string password, bool rememberMe, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> RegisterCustomerAsync(RegisterUserRequest request, CancellationToken cancellationToken = default);
    Task<bool> HasPendingTwoFactorUserAsync(CancellationToken cancellationToken = default);
    Task<AuthSignInResult> TwoFactorAuthenticatorSignInAsync(string code, bool rememberMe, bool rememberMachine, CancellationToken cancellationToken = default);
    Task<AuthSignInResult> TwoFactorRecoveryCodeSignInAsync(string recoveryCode, CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
    Task<string?> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default);
}
