using System.ComponentModel.DataAnnotations;
using Dreamflykit.Web.Models.Account;

namespace Dreamflykit.Web.Tests;

public sealed class AccountViewModelValidationTests
{
    [Fact]
    public void ForgotPasswordViewModel_WithInvalidEmail_FailsValidation()
    {
        var model = new ForgotPasswordViewModel
        {
            Email = "invalid-email"
        };

        var context = new ValidationContext(model);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(model, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(ForgotPasswordViewModel.Email)));
    }

    [Fact]
    public void ResetPasswordViewModel_WithMismatchedPasswords_FailsValidation()
    {
        var model = new ResetPasswordViewModel
        {
            Email = "user@dreamflykit.com",
            Code = "valid-token-code",
            Password = "SecurePassword123!",
            ConfirmPassword = "DifferentPassword123!"
        };

        var context = new ValidationContext(model);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(model, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.ErrorMessage != null && r.ErrorMessage.Contains("match"));
    }
}
