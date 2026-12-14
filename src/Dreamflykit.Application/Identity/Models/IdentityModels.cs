namespace Dreamflykit.Application.Identity.Models;

public sealed class UserProfileDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string PhoneNumber { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool TwoFactorEnabled { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}

public sealed class AuthSignInResult
{
    public bool Succeeded { get; init; }
    public bool RequiresTwoFactor { get; init; }
    public bool IsLockedOut { get; init; }
    public UserProfileDto? User { get; init; }
}

public sealed class AuthOperationResult
{
    public bool Succeeded { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    public UserProfileDto? User { get; init; }
}

public sealed class RegisterUserRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
}

public sealed class MfaSetupInfo
{
    public string SharedKey { get; init; } = string.Empty;
    public string AuthenticatorUri { get; init; } = string.Empty;
}

public sealed class MfaEnrollmentResult
{
    public bool Succeeded { get; init; }
    public IReadOnlyList<string> RecoveryCodes { get; init; } = Array.Empty<string>();
}

public sealed class MfaStatusInfo
{
    public bool Found { get; init; }
    public bool Is2faEnabled { get; init; }
    public int RecoveryCodesLeft { get; init; }
}

public sealed class AdminUserSummary
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = "N/A";
    public string FullName { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = "N/A";
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
    public bool IsLockedOut { get; init; }
    public bool IsActive { get; init; }
    public DateTime? LockoutEnd { get; init; }
}

public sealed class AdminSellerSummary
{
    public Guid SellerId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = "N/A";
    public string PhoneNumber { get; init; } = "N/A";
    public bool IsActive { get; init; }
    public bool IsLockedOut { get; init; }
    public int TotalProducts { get; init; }
    public int PendingProducts { get; init; }
    public int ApprovedProducts { get; init; }
    public IReadOnlyList<string> AssignedCategoryNames { get; init; } = Array.Empty<string>();
}

public sealed class AdminSellerDetails
{
    public Guid SellerId { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public List<Guid> SelectedCategoryIds { get; init; } = new();
}

public sealed class CreateSellerCommand
{
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public IReadOnlyList<Guid> SelectedCategoryIds { get; init; } = Array.Empty<Guid>();
}

public sealed class UpdateSellerCommand
{
    public Guid SellerId { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public IReadOnlyList<Guid> SelectedCategoryIds { get; init; } = Array.Empty<Guid>();
}

public sealed class AdminActionResult
{
    public bool Found { get; init; } = true;
    public bool Succeeded { get; init; }
    public string? Message { get; init; }
    public string? ErrorField { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static AdminActionResult NotFound() => new() { Found = false, Succeeded = false };
    public static AdminActionResult Ok(string? message = null) => new() { Found = true, Succeeded = true, Message = message };
    public static AdminActionResult Fail(string message, string? field = null, IReadOnlyList<string>? errors = null) =>
        new() { Found = true, Succeeded = false, Message = message, ErrorField = field, Errors = errors ?? Array.Empty<string>() };
}
