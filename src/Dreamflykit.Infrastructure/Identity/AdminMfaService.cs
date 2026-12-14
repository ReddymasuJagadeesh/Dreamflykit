using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Dreamflykit.Infrastructure.Identity;

public sealed class AdminMfaService : IAdminMfaService
{
    private const string AuthenticatorUriFormat = "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly UrlEncoder _urlEncoder;
    private readonly ILogger<AdminMfaService> _logger;

    public AdminMfaService(
        UserManager<ApplicationUser> userManager,
        UrlEncoder urlEncoder,
        ILogger<AdminMfaService> logger)
    {
        _userManager = userManager;
        _urlEncoder = urlEncoder;
        _logger = logger;
    }

    public async Task<MfaSetupInfo?> GetSetupInfoAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(principal);
        if (user is null)
        {
            return null;
        }

        var unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(unformattedKey))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        var email = await _userManager.GetEmailAsync(user) ?? user.UserName ?? "admin";
        return new MfaSetupInfo
        {
            SharedKey = FormatKey(unformattedKey!),
            AuthenticatorUri = GenerateQrCodeUri(email, unformattedKey!)
        };
    }

    public async Task<MfaEnrollmentResult?> VerifyAndEnableAsync(
        ClaimsPrincipal principal,
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(principal);
        if (user is null)
        {
            return null;
        }

        var cleanCode = verificationCode
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Trim();

        var is2faTokenValid = await _userManager.VerifyTwoFactorTokenAsync(
            user,
            _userManager.Options.Tokens.AuthenticatorTokenProvider,
            cleanCode);

        if (!is2faTokenValid)
        {
            return new MfaEnrollmentResult { Succeeded = false };
        }

        await _userManager.SetTwoFactorEnabledAsync(user, true);
        _logger.LogInformation("Administrator '{UserId}' successfully enrolled and enabled TOTP MFA.", user.Id);

        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        return new MfaEnrollmentResult
        {
            Succeeded = true,
            RecoveryCodes = recoveryCodes?.ToArray() ?? Array.Empty<string>()
        };
    }

    public async Task<MfaStatusInfo> GetStatusAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(principal);
        if (user is null)
        {
            return new MfaStatusInfo { Found = false };
        }

        var count = await _userManager.CountRecoveryCodesAsync(user);
        return new MfaStatusInfo
        {
            Found = true,
            Is2faEnabled = user.TwoFactorEnabled,
            RecoveryCodesLeft = count
        };
    }

    private static string FormatKey(string unformattedKey)
    {
        var result = new StringBuilder();
        var currentPosition = 0;
        while (currentPosition + 4 < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
            currentPosition += 4;
        }
        if (currentPosition < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition));
        }
        return result.ToString().ToLowerInvariant();
    }

    private string GenerateQrCodeUri(string email, string unformattedKey)
    {
        return string.Format(
            AuthenticatorUriFormat,
            _urlEncoder.Encode("Dreamflykit"),
            _urlEncoder.Encode(email),
            unformattedKey);
    }
}
