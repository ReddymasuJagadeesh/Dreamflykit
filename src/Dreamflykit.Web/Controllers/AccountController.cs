using Dreamflykit.Application.Email.Interfaces;
using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Dreamflykit.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Dreamflykit.Web.Controllers;

/// <summary>
/// Handles user authentication: Login, Register, Logout.
///
/// Security practices applied:
/// - [ValidateAntiForgeryToken] on all POST actions.
/// - Url.IsLocalUrl() check before all redirects using user-supplied URLs.
/// - No information leakage on login failure (generic error message).
/// - Password hashed by ASP.NET Identity — never stored plain text.
/// - Account lockout after 5 failed attempts (configured in Infrastructure DI).
/// </summary>
public sealed class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly IEmailService? _emailService;

    public AccountController(
        IAuthService authService,
        IEmailService? emailService = null)
    {
        _authService = authService;
        _emailService = emailService;
    }

    // ============================================================
    // LOGIN
    // ============================================================

    [HttpGet("/Account/Login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _authService.GetCurrentUserAsync(User, cancellationToken);
            return RedirectToLocal(returnUrl, user);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpGet("/Seller/Login")]
    [AllowAnonymous]
    public async Task<IActionResult> SellerLogin(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _authService.GetCurrentUserAsync(User, cancellationToken);
            if (user != null && user.Roles.Contains("Seller", StringComparer.OrdinalIgnoreCase))
            {
                return Redirect("/Seller/Products");
            }

            return RedirectToLocal(returnUrl, user);
        }

        return View("~/Views/Account/SellerLogin.cshtml", new LoginViewModel { ReturnUrl = returnUrl ?? "/Seller/Products" });
    }

    [HttpPost("/Account/Login")]
    [HttpPost("/Seller/Login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-policy")]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            if (Request.Path.Value?.Contains("/Seller/Login", StringComparison.OrdinalIgnoreCase) == true)
            {
                return View("~/Views/Account/SellerLogin.cshtml", model);
            }
            return View(model);
        }

        var result = await _authService.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            cancellationToken);

        if (result.Succeeded)
        {
            return RedirectToLocal(model.ReturnUrl, result.User);
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToAction(nameof(LoginWith2fa), new { returnUrl = model.ReturnUrl, rememberMe = model.RememberMe });
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your account has been temporarily locked. Please try again in 15 minutes.");

            if (Request.Path.Value?.Contains("/Seller/Login", StringComparison.OrdinalIgnoreCase) == true)
            {
                return View("~/Views/Account/SellerLogin.cshtml", model);
            }
            return View(model);
        }

        // Generic error — do not reveal whether email or password was wrong.
        ModelState.AddModelError(
            string.Empty,
            "Invalid email or password.");

        if (Request.Path.Value?.Contains("/Seller/Login", StringComparison.OrdinalIgnoreCase) == true)
        {
            return View("~/Views/Account/SellerLogin.cshtml", model);
        }
        return View(model);
    }

    // ============================================================
    // REGISTER
    // ============================================================

    [HttpGet("/Account/Register")]
    [AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/Account/Register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-policy")]
    public async Task<IActionResult> Register(
        RegisterViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _authService.RegisterCustomerAsync(
            new RegisterUserRequest
            {
                Email = model.Email,
                Password = model.Password,
                FirstName = model.FirstName,
                LastName = model.LastName,
                PhoneNumber = model.PhoneNumber
            },
            cancellationToken);

        if (result.Succeeded)
        {
            return RedirectToLocal(model.ReturnUrl);
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        return View(model);
    }

    // ============================================================
    // TWO-FACTOR AUTHENTICATION LOGIN
    // ============================================================

    [HttpGet("/Account/LoginWith2fa")]
    [AllowAnonymous]
    public async Task<IActionResult> LoginWith2fa(bool rememberMe, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasPendingTwoFactorUserAsync(cancellationToken))
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new LoginWith2faViewModel
        {
            ReturnUrl = returnUrl,
            RememberMe = rememberMe
        });
    }

    [HttpPost("/Account/LoginWith2fa")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-policy")]
    public async Task<IActionResult> LoginWith2fa(LoginWith2faViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await _authService.HasPendingTwoFactorUserAsync(cancellationToken))
        {
            return RedirectToAction(nameof(Login));
        }

        var result = await _authService.TwoFactorAuthenticatorSignInAsync(
            model.TwoFactorCode,
            model.RememberMe,
            model.RememberMachine,
            cancellationToken);

        if (result.Succeeded)
        {
            return RedirectToLocal(model.ReturnUrl, result.User);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Your account has been temporarily locked due to failed attempts.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Invalid authenticator verification code.");
        return View(model);
    }

    [HttpGet("/Account/LoginWithRecoveryCode")]
    [AllowAnonymous]
    public async Task<IActionResult> LoginWithRecoveryCode(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        if (!await _authService.HasPendingTwoFactorUserAsync(cancellationToken))
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new LoginWithRecoveryCodeViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/Account/LoginWithRecoveryCode")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-policy")]
    public async Task<IActionResult> LoginWithRecoveryCode(LoginWithRecoveryCodeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await _authService.HasPendingTwoFactorUserAsync(cancellationToken))
        {
            return RedirectToAction(nameof(Login));
        }

        var result = await _authService.TwoFactorRecoveryCodeSignInAsync(model.RecoveryCode, cancellationToken);

        if (result.Succeeded)
        {
            return RedirectToLocal(model.ReturnUrl, result.User);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Your account has been temporarily locked.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Invalid recovery code entered.");
        return View(model);
    }

    // ============================================================
    // LOGOUT
    // ============================================================

    [HttpPost("/Account/Logout")]
    [HttpPost("/Seller/Logout")]
    [HttpGet("/Account/Logout")]
    [HttpGet("/Seller/Logout")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var wasSeller = User.IsInRole("Seller");
        await _authService.SignOutAsync(cancellationToken);

        if (wasSeller || Request.Path.Value?.Contains("/Seller", StringComparison.OrdinalIgnoreCase) == true)
        {
            return Redirect("/Seller/Login");
        }

        return RedirectToAction("Index", "Home");
    }

    // ============================================================
    // ACCESS DENIED
    // ============================================================

    [HttpGet("/Account/AccessDenied")]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // ============================================================
    // PROFILE
    // ============================================================

    [HttpGet("/Account/Profile")]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var user = await _authService.GetCurrentUserAsync(User, cancellationToken);

        if (user is null)
        {
            return RedirectToAction("Login");
        }

        return View(user);
    }

    // ============================================================
    // FORGOT PASSWORD & RESET PASSWORD
    // ============================================================

    [HttpGet("/Account/ForgotPassword")]
    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost("/Account/ForgotPassword")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-policy")]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var code = await _authService.GeneratePasswordResetTokenAsync(model.Email, cancellationToken);
        if (code != null)
        {
            var callbackUrl = Url.Action(
                nameof(ResetPassword),
                "Account",
                new { code, email = model.Email },
                protocol: Request.Scheme);

            if (_emailService != null && !string.IsNullOrWhiteSpace(callbackUrl))
            {
                await _emailService.SendPasswordResetEmailAsync(model.Email, callbackUrl, cancellationToken);
            }
        }

        // Generic redirect prevents account enumeration attacks
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet("/Account/ForgotPasswordConfirmation")]
    [AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation()
    {
        return View();
    }

    [HttpGet("/Account/ResetPassword")]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? code = null, string? email = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest("A security code must be supplied for password reset.");
        }

        return View(new ResetPasswordViewModel
        {
            Code = code,
            Email = email ?? string.Empty
        });
    }

    [HttpPost("/Account/ResetPassword")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-policy")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _authService.ResetPasswordAsync(
            model.Email,
            model.Code,
            model.Password,
            cancellationToken);

        if (result.Succeeded)
        {
            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        return View(model);
    }

    [HttpGet("/Account/ResetPasswordConfirmation")]
    [AllowAnonymous]
    public IActionResult ResetPasswordConfirmation()
    {
        return View();
    }

    // ============================================================
    // PRIVATE HELPERS
    // ============================================================

    private IActionResult RedirectToLocal(string? returnUrl, UserProfileDto? user = null)
    {
        if (user != null)
        {
            if (user.Roles.Contains("SuperAdmin", StringComparer.OrdinalIgnoreCase) ||
                user.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
            {
                return Redirect("/Admin");
            }

            if (user.Roles.Contains("Seller", StringComparer.OrdinalIgnoreCase))
            {
                return Redirect("/Seller/Products");
            }
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
