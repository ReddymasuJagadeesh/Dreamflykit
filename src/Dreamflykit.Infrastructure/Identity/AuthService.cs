using System.Security.Claims;
using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Microsoft.AspNetCore.Identity;

namespace Dreamflykit.Infrastructure.Identity;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IUserProfileLookupService _profileLookup;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IUserProfileLookupService profileLookup)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _profileLookup = profileLookup;
    }

    public Task<UserProfileDto?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
        => _profileLookup.GetByPrincipalAsync(principal, cancellationToken);

    public async Task<AuthSignInResult> PasswordSignInAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken = default)
    {
        var result = await _signInManager.PasswordSignInAsync(
            email,
            password,
            rememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var user = await _userManager.FindByEmailAsync(email);
            var profile = user is null ? null : await MapUserProfileAsync(user);
            return new AuthSignInResult { Succeeded = true, User = profile };
        }

        return new AuthSignInResult
        {
            Succeeded = false,
            RequiresTwoFactor = result.RequiresTwoFactor,
            IsLockedOut = result.IsLockedOut
        };
    }

    public async Task<AuthOperationResult> RegisterCustomerAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            IsActive = true
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return new AuthOperationResult
            {
                Succeeded = false,
                Errors = result.Errors.Select(e => e.Description).ToList()
            };
        }

        await _userManager.AddToRoleAsync(user, "Customer");
        await _signInManager.SignInAsync(user, isPersistent: false);

        return new AuthOperationResult
        {
            Succeeded = true,
            User = await MapUserProfileAsync(user)
        };
    }

    public async Task<bool> HasPendingTwoFactorUserAsync(CancellationToken cancellationToken = default)
        => await _signInManager.GetTwoFactorAuthenticationUserAsync() is not null;

    public async Task<AuthSignInResult> TwoFactorAuthenticatorSignInAsync(
        string code,
        bool rememberMe,
        bool rememberMachine,
        CancellationToken cancellationToken = default)
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            return new AuthSignInResult();
        }

        var cleanCode = code.Replace(" ", string.Empty).Replace("-", string.Empty).Trim();
        var result = await _signInManager.TwoFactorAuthenticatorSignInAsync(cleanCode, rememberMe, rememberMachine);

        if (result.Succeeded)
        {
            return new AuthSignInResult
            {
                Succeeded = true,
                User = await MapUserProfileAsync(user)
            };
        }

        return new AuthSignInResult
        {
            Succeeded = false,
            IsLockedOut = result.IsLockedOut,
            User = await MapUserProfileAsync(user)
        };
    }

    public async Task<AuthSignInResult> TwoFactorRecoveryCodeSignInAsync(
        string recoveryCode,
        CancellationToken cancellationToken = default)
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            return new AuthSignInResult();
        }

        var cleanCode = recoveryCode.Replace(" ", string.Empty).Trim();
        var result = await _signInManager.TwoFactorRecoveryCodeSignInAsync(cleanCode);

        if (result.Succeeded)
        {
            return new AuthSignInResult
            {
                Succeeded = true,
                User = await MapUserProfileAsync(user)
            };
        }

        return new AuthSignInResult
        {
            Succeeded = false,
            IsLockedOut = result.IsLockedOut,
            User = await MapUserProfileAsync(user)
        };
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default)
        => _signInManager.SignOutAsync();

    public async Task<string?> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return null;
        }

        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<AuthOperationResult> ResetPasswordAsync(
        string email,
        string code,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // Preserve non-enumeration behavior
            return new AuthOperationResult { Succeeded = true };
        }

        var result = await _userManager.ResetPasswordAsync(user, code, newPassword);
        return new AuthOperationResult
        {
            Succeeded = result.Succeeded,
            Errors = result.Errors.Select(e => e.Description).ToList()
        };
    }

    private async Task<UserProfileDto> MapUserProfileAsync(ApplicationUser user)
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
