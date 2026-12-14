using System.Security.Claims;
using Dreamflykit.Application.Identity.Models;

namespace Dreamflykit.Application.Identity.Interfaces;

public interface IAdminMfaService
{
    Task<MfaSetupInfo?> GetSetupInfoAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
    Task<MfaEnrollmentResult?> VerifyAndEnableAsync(ClaimsPrincipal principal, string verificationCode, CancellationToken cancellationToken = default);
    Task<MfaStatusInfo> GetStatusAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
}
