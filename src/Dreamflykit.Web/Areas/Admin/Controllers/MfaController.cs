using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace Dreamflykit.Web.Areas.Admin.Controllers;

[Route("Admin/[controller]")]
public sealed class MfaController : AdminBaseController
{
    private readonly IAdminMfaService _mfaService;

    public MfaController(IAdminMfaService mfaService)
    {
        _mfaService = mfaService;
    }

    [HttpGet("Setup")]
    public async Task<IActionResult> Setup(CancellationToken ct)
    {
        var info = await _mfaService.GetSetupInfoAsync(User, ct);
        if (info == null)
        {
            return Challenge();
        }

        return View(new MfaSetupViewModel
        {
            SharedKey = info.SharedKey,
            AuthenticatorUri = info.AuthenticatorUri
        });
    }

    [HttpPost("Setup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(MfaSetupViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var info = await _mfaService.GetSetupInfoAsync(User, ct);
            if (info == null)
            {
                return Challenge();
            }

            return View(new MfaSetupViewModel
            {
                SharedKey = info.SharedKey,
                AuthenticatorUri = info.AuthenticatorUri,
                VerificationCode = model.VerificationCode
            });
        }

        var result = await _mfaService.VerifyAndEnableAsync(User, model.VerificationCode, ct);
        if (result == null)
        {
            return Challenge();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                nameof(model.VerificationCode),
                "Verification code is invalid or has expired. Please check your authenticator clock and try again.");

            var info = await _mfaService.GetSetupInfoAsync(User, ct);
            return View(new MfaSetupViewModel
            {
                SharedKey = info?.SharedKey ?? string.Empty,
                AuthenticatorUri = info?.AuthenticatorUri ?? string.Empty
            });
        }

        return View("RecoveryCodes", new MfaRecoveryCodesViewModel
        {
            RecoveryCodes = result.RecoveryCodes.ToArray()
        });
    }

    [HttpGet("Status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var status = await _mfaService.GetStatusAsync(User, ct);
        if (!status.Found)
        {
            return Challenge();
        }

        return View(new MfaStatusViewModel
        {
            Is2faEnabled = status.Is2faEnabled,
            RecoveryCodesLeft = status.RecoveryCodesLeft
        });
    }
}
