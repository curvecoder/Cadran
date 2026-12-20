using System.ComponentModel.DataAnnotations;
using Ledger.Features.Security.Models;
using Ledger.Features.Security.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Ledger.Features.Security.Pages;

[Authorize]
public class EnableMfaModel(
    UserManager<ApplicationUser> userManager,
    IAuthService authService,
    IStringLocalizer localizer) : PageModel
{
    public string SharedKey { get; set; } = string.Empty;
    public string AuthenticatorUri { get; set; } = string.Empty;
    public string QrCodeBase64 { get; set; } = string.Empty;
    public bool Is2faEnabled { get; set; }
    public IEnumerable<string>? RecoveryCodes { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Auth.ConfirmationCodeRequired")]
        [StringLength(7, ErrorMessage = "Auth.TwoFactorCodeLength", MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "Auth.TwoFactorCode")]
        public string Code { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken = default)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound(localizer["Auth.UserNotFound"].Value);
        }

        Is2faEnabled = await userManager.GetTwoFactorEnabledAsync(user);

        var setup = await authService.GenerateMfaSetupAsync(user, cancellationToken);
        SharedKey = setup.SharedKey;
        AuthenticatorUri = setup.AuthenticatorUri;
        QrCodeBase64 = setup.QrCodeBase64;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken = default)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound(localizer["Auth.UserNotFound"].Value);
        }

        if (!ModelState.IsValid)
        {
            var setup = await authService.GenerateMfaSetupAsync(user, cancellationToken);
            SharedKey = setup.SharedKey;
            AuthenticatorUri = setup.AuthenticatorUri;
            QrCodeBase64 = setup.QrCodeBase64;
            return Page();
        }

        var succeeded = await authService.VerifyAndEnableMfaAsync(user, Input.Code, cancellationToken);
        if (!succeeded)
        {
            ModelState.AddModelError("Input.Code", localizer["Auth.ConfirmationCodeInvalid"].Value);
            var setup = await authService.GenerateMfaSetupAsync(user, cancellationToken);
            SharedKey = setup.SharedKey;
            AuthenticatorUri = setup.AuthenticatorUri;
            QrCodeBase64 = setup.QrCodeBase64;
            return Page();
        }

        RecoveryCodes = await authService.GenerateRecoveryCodesAsync(user, cancellationToken);
        Is2faEnabled = true;

        TempData["SuccessMessage"] = localizer["Auth.MfaEnabledSuccess"].Value;
        return Page();
    }
}
